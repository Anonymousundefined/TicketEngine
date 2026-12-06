using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;
using TicketEngine.Domain.Entities;
using TicketEngine.Infrastructure.Persistence;

namespace TicketEngine.Infrastructure.Services;

public class RazorpayPaymentService : IRazorpayPaymentService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly IBookingService _bookingService;
    private readonly AppDbContext _db;
    private readonly OutboxQueue _outboxQueue;

    public RazorpayPaymentService(
        HttpClient httpClient,
        IConfiguration config,
        IBookingService bookingService,
        AppDbContext db,
        OutboxQueue outboxQueue)
    {
        _httpClient = httpClient;
        _config = config;
        _bookingService = bookingService;
        _db = db;
        _outboxQueue = outboxQueue;
    }

    public async Task<CreateRazorpayOrderResponse> CreateOrderAsync(
        CreateRazorpayOrderRequest request,
        string userId,
        CancellationToken ct = default)
    {
        var keyId = (_config["Razorpay:KeyId"] ?? string.Empty).Trim();
        var keySecret = (_config["Razorpay:KeySecret"] ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
        {
            throw new InvalidOperationException("Razorpay credentials are not configured on the server (Razorpay:KeyId / Razorpay:KeySecret).");
        }

        if (request.SeatIds is null || request.SeatIds.Count == 0)
        {
            throw new InvalidOperationException("Select at least one seat to continue.");
        }

        var distinctSeatIds = request.SeatIds.Where(id => id != Guid.Empty).Distinct().OrderBy(id => id).ToList();
        if (distinctSeatIds.Count == 0)
        {
            throw new InvalidOperationException("Select at least one valid seat.");
        }

        // 1. Atomically lock all selected seats for 5 minutes in deterministic GUID order
        var holdResult = await _bookingService.HoldSeatAsync(new HoldSeatRequest(request.EventId, distinctSeatIds), userId, ct);
        if (holdResult.StatusCode != 200)
        {
            using var errDoc = JsonDocument.Parse(holdResult.JsonBody);
            var errMsg = errDoc.RootElement.TryGetProperty("error", out var prop)
                ? prop.GetString()
                : "Could not lock selected seats for payment.";
            throw new InvalidOperationException(errMsg ?? "Could not lock selected seats for payment.");
        }

        var hold = JsonSerializer.Deserialize<HoldSeatResponse>(holdResult.JsonBody)
            ?? throw new InvalidOperationException("Invalid seat hold response.");

        var amountInPaise = (int)Math.Round(hold.TotalAmount * 100m, MidpointRounding.AwayFromZero);
        if (amountInPaise < 100)
        {
            await _bookingService.ReleaseSeatHoldAsync(new ReleaseSeatHoldRequest(request.EventId, distinctSeatIds), userId, ct);
            throw new InvalidOperationException("Total ticket amount must be at least ₹1.00 for Razorpay checkout.");
        }

        // 2. Create real Razorpay Order via REST API for the combined seat total
        var firstId = distinctSeatIds[0];
        var receipt = $"te_{distinctSeatIds.Count}_{firstId:N}"[..32];
        var orderPayload = new
        {
            amount = amountInPaise,
            currency = "INR",
            receipt,
            notes = new
            {
                eventId = request.EventId.ToString(),
                seatCount = distinctSeatIds.Count,
                seatIds = string.Join(",", distinctSeatIds),
                userId
            }
        };

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders");
        var basicToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{keyId}:{keySecret}"));
        httpReq.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicToken);
        httpReq.Content = new StringContent(JsonSerializer.Serialize(orderPayload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(httpReq, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            await _bookingService.ReleaseSeatHoldAsync(new ReleaseSeatHoldRequest(request.EventId, distinctSeatIds), userId, ct);
            throw new InvalidOperationException($"Razorpay order creation failed ({(int)response.StatusCode}): {responseBody}");
        }

        using var doc = JsonDocument.Parse(responseBody);
        var orderId = doc.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Razorpay did not return an order ID.");

        return new CreateRazorpayOrderResponse(
            OrderId: orderId,
            KeyId: keyId,
            AmountInPaise: amountInPaise,
            Currency: "INR",
            EventId: hold.EventId,
            SeatIds: hold.SeatIds,
            SeatLabel: hold.SeatLabel,
            HoldExpiresAtUtc: hold.HoldExpiresAtUtc
        );
    }

    public async Task<BookingResult> VerifyAndConfirmPaymentAsync(
        VerifyRazorpayPaymentRequest request,
        string userId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var keySecret = (_config["Razorpay:KeySecret"] ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(keySecret))
        {
            return new BookingResult(500, JsonSerializer.Serialize(new { error = "Razorpay secret is not configured." }));
        }

        if (string.IsNullOrWhiteSpace(request.RazorpayOrderId) ||
            string.IsNullOrWhiteSpace(request.RazorpayPaymentId) ||
            string.IsNullOrWhiteSpace(request.RazorpaySignature))
        {
            return new BookingResult(400, JsonSerializer.Serialize(new { error = "Missing Razorpay payment verification fields." }));
        }

        var paymentId = request.RazorpayPaymentId.Trim();
        var payload = $"{request.RazorpayOrderId.Trim()}|{paymentId}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(keySecret));
        var computedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        var computedHex = Convert.ToHexString(computedBytes).ToLowerInvariant();
        var providedHex = request.RazorpaySignature.Trim().ToLowerInvariant();

        var isValid = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHex),
            Encoding.UTF8.GetBytes(providedHex)
        );

        if (!isValid)
        {
            return new BookingResult(401, JsonSerializer.Serialize(new { error = "Invalid Razorpay payment signature." }));
        }

        var confirmResult = await _bookingService.ConfirmPaymentAsync(
            new ConfirmPaymentRequest(
                EventId: request.EventId,
                SeatIds: request.SeatIds,
                PaymentMethod: "Razorpay",
                PaymentReference: paymentId
            ),
            userId,
            idempotencyKey,
            ct
        );

        if (confirmResult.StatusCode == 409)
        {
            var refundQueued = await EnqueueRefundCompensationAsync(
                paymentId,
                "Seat hold expired or seat became unavailable before booking commit.",
                ct);

            var detail = "Seat hold expired or was taken before booking completed.";
            if (refundQueued)
            {
                return new BookingResult(
                    409,
                    JsonSerializer.Serialize(new
                    {
                        error = $"{detail} Automatic refund has been queued for payment {paymentId}.",
                        refundQueued = true,
                        paymentId
                    })
                );
            }
        }

        return confirmResult;
    }

    public async Task RefundPaymentAsync(RazorpayRefundOutboxPayload payload, CancellationToken ct = default)
    {
        var keyId = (_config["Razorpay:KeyId"] ?? string.Empty).Trim();
        var keySecret = (_config["Razorpay:KeySecret"] ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
        {
            throw new InvalidOperationException("Razorpay credentials are not configured for refund.");
        }

        if (string.IsNullOrWhiteSpace(payload.PaymentId))
        {
            throw new InvalidOperationException("Razorpay PaymentId is required for refund.");
        }

        var refundBody = payload.AmountInPaise.HasValue
            ? JsonSerializer.Serialize(new { amount = payload.AmountInPaise.Value, notes = new { reason = payload.Reason } })
            : JsonSerializer.Serialize(new { notes = new { reason = payload.Reason } });

        using var httpReq = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.razorpay.com/v1/payments/{Uri.EscapeDataString(payload.PaymentId.Trim())}/refund");

        var basicToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{keyId}:{keySecret}"));
        httpReq.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicToken);
        httpReq.Content = new StringContent(refundBody, Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(httpReq, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Razorpay refund failed for {payload.PaymentId} ({(int)response.StatusCode}): {body}");
        }
    }

    private async Task<bool> EnqueueRefundCompensationAsync(string paymentId, string reason, CancellationToken ct)
    {
        var refundKey = $"refund:{paymentId}";
        if (refundKey.Length > 128)
            refundKey = refundKey[..128];

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var alreadyQueued = await _db.IdempotencyRecords
                .AsNoTracking()
                .AnyAsync(i => i.Key == refundKey, ct);

            if (alreadyQueued)
            {
                await tx.RollbackAsync(ct);
                return true;
            }

            var outboxMsg = new OutboxMessage
            {
                EventType = "RefundPayment",
                PayloadJson = JsonSerializer.Serialize(new RazorpayRefundOutboxPayload(paymentId, null, reason)),
                Status = "Pending"
            };

            _db.OutboxMessages.Add(outboxMsg);
            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Key = refundKey,
                StatusCode = 202,
                ResponseBody = JsonSerializer.Serialize(new { queued = true, outboxMessageId = outboxMsg.Id })
            });

            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            _outboxQueue.TryEnqueue(outboxMsg.Id);
            return true;
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            return await _db.IdempotencyRecords.AsNoTracking().AnyAsync(i => i.Key == refundKey, ct);
        }
    }
}
