using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TicketEngine.Application.Interfaces;
using TicketEngine.Domain.Entities;
using TicketEngine.Infrastructure.Persistence;

namespace TicketEngine.Infrastructure.Services;

public sealed class OutboxWorkerService : BackgroundService
{
    private const int MaxRetries = 5;
    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(15);

    private readonly OutboxQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxWorkerService> _logger;

    public OutboxWorkerService(
        OutboxQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxWorkerService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var sweepTimer = new PeriodicTimer(SweepInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (_queue.Reader.TryRead(out var messageId))
                {
                    await ProcessByIdAsync(messageId, stoppingToken);
                }

                await ProcessDueBatchAsync(stoppingToken);

                var waitForChannel = _queue.Reader.WaitToReadAsync(stoppingToken).AsTask();
                var waitForTimer = sweepTimer.WaitForNextTickAsync(stoppingToken).AsTask();
                await Task.WhenAny(waitForChannel, waitForTimer);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in OutboxWorkerService loop.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }

    private async Task ProcessByIdAsync(Guid messageId, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var razorpayService = scope.ServiceProvider.GetRequiredService<IRazorpayPaymentService>();

        var msg = await db.OutboxMessages.FirstOrDefaultAsync(m => m.Id == messageId, ct);
        if (msg is null || msg.Status == "Processed" || msg.Status == "Failed")
            return;

        await DispatchMessageAsync(db, emailSender, razorpayService, msg, ct);
    }

    private async Task ProcessDueBatchAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var razorpayService = scope.ServiceProvider.GetRequiredService<IRazorpayPaymentService>();

        var now = DateTime.UtcNow;
        var dueIds = await db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.Status == "Pending" && (m.NextRetryAtUtc == null || m.NextRetryAtUtc <= now))
            .OrderBy(m => m.CreatedAtUtc)
            .Take(25)
            .Select(m => m.Id)
            .ToListAsync(ct);

        foreach (var id in dueIds)
        {
            var msg = await db.OutboxMessages.FirstOrDefaultAsync(m => m.Id == id && m.Status == "Pending", ct);
            if (msg is null)
                continue;

            await DispatchMessageAsync(db, emailSender, razorpayService, msg, ct);
        }
    }

    private async Task DispatchMessageAsync(
        AppDbContext db,
        IEmailSender emailSender,
        IRazorpayPaymentService razorpayService,
        OutboxMessage msg,
        CancellationToken ct)
    {
        msg.Status = "Processing";
        await db.SaveChangesAsync(ct);

        try
        {
            switch (msg.EventType)
            {
                case "BookingConfirmed":
                    var model = JsonSerializer.Deserialize<BookingTicketEmailModel>(msg.PayloadJson)
                        ?? throw new InvalidOperationException("Invalid BookingTicketEmailModel payload.");
                    await emailSender.SendBookingConfirmationAsync(model, ct);
                    break;

                case "RefundPayment":
                    var refundPayload = JsonSerializer.Deserialize<RazorpayRefundOutboxPayload>(msg.PayloadJson)
                        ?? throw new InvalidOperationException("Invalid RazorpayRefundOutboxPayload payload.");
                    await razorpayService.RefundPaymentAsync(refundPayload, ct);
                    break;

                case "RefundInitiatedEmail":
                    var refundEmailModel = JsonSerializer.Deserialize<RefundInitiatedEmailModel>(msg.PayloadJson)
                        ?? throw new InvalidOperationException("Invalid RefundInitiatedEmailModel payload.");
                    await emailSender.SendRefundInitiatedAsync(refundEmailModel, ct);
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported outbox EventType: {msg.EventType}");
            }

            msg.Status = "Processed";
            msg.ProcessedAtUtc = DateTime.UtcNow;
            msg.LastError = null;
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            msg.RetryCount++;
            msg.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;

            if (msg.RetryCount >= MaxRetries)
            {
                msg.Status = "Failed";
                _logger.LogError(ex, "OutboxMessage {OutboxId} ({EventType}) failed permanently after {Retries} retries.",
                    msg.Id, msg.EventType, msg.RetryCount);
            }
            else
            {
                msg.Status = "Pending";
                var delaySeconds = Math.Pow(2, msg.RetryCount) * 5;
                msg.NextRetryAtUtc = DateTime.UtcNow.AddSeconds(delaySeconds);
                _logger.LogWarning(ex, "OutboxMessage {OutboxId} retry {Retry}/{Max} scheduled in {Delay}s.",
                    msg.Id, msg.RetryCount, MaxRetries, delaySeconds);
            }

            await db.SaveChangesAsync(ct);
        }
    }
}
