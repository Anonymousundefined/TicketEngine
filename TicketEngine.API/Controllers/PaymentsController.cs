using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using TicketEngine.API.Hubs;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IHubContext<SeatHub> _hubContext;
    private readonly IRazorpayPaymentService _razorpayService;

    public PaymentsController(IRazorpayPaymentService razorpayService, IHubContext<SeatHub> hubContext)
    {
        _razorpayService = razorpayService;
        _hubContext = hubContext;
    }

    [HttpPost("create-order")]
    public async Task<ActionResult<CreateRazorpayOrderResponse>> CreateOrder(
        [FromBody] CreateRazorpayOrderRequest request,
        CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        try
        {
            var order = await _razorpayService.CreateOrderAsync(request, userId, ct);
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyPayment(
        [FromBody] VerifyRazorpayPaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new { error = "Idempotency-Key header is required." });
        }

        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var result = await _razorpayService.VerifyAndConfirmPaymentAsync(request, userId, idempotencyKey, ct);

        if (result.StatusCode is >= 200 and < 300)
        {
            await BroadcastSeatsBookedAsync(result.JsonBody, null, null, ct);
        }

        if (result.IsDuplicate)
        {
            Response.Headers["X-Idempotent-Replay"] = "true";
        }

        return new ContentResult
        {
            StatusCode = result.StatusCode,
            Content = result.JsonBody,
            ContentType = "application/json"
        };
    }

    private string? GetUserId() =>
        User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task BroadcastSeatsBookedAsync(string jsonBody, Guid? fallbackEventId, Guid? fallbackSeatId, CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            var root = doc.RootElement;

            string? eventId = fallbackEventId?.ToString();
            if (root.TryGetProperty("eventId", out var evProp) && evProp.ValueKind == JsonValueKind.String)
            {
                eventId = evProp.GetString();
            }
            else if (root.TryGetProperty("EventId", out var evPascal) && evPascal.ValueKind == JsonValueKind.String)
            {
                eventId = evPascal.GetString();
            }

            var seatIds = new List<string>();
            if (root.TryGetProperty("seatIds", out var idsArr) && idsArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in idsArr.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                        seatIds.Add(item.GetString()!);
                }
            }
            else if (root.TryGetProperty("seatId", out var seatProp) && seatProp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(seatProp.GetString()))
            {
                seatIds.Add(seatProp.GetString()!);
            }
            else if (root.TryGetProperty("SeatId", out var seatPascal) && seatPascal.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(seatPascal.GetString()))
            {
                seatPascal.GetString();
                if (!string.IsNullOrWhiteSpace(seatPascal.GetString()))
                    seatIds.Add(seatPascal.GetString()!);
            }

            if (seatIds.Count == 0 && fallbackSeatId.HasValue)
            {
                seatIds.Add(fallbackSeatId.Value.ToString());
            }

            if (!string.IsNullOrWhiteSpace(eventId) && seatIds.Count > 0)
            {
                await _hubContext.Clients
                    .Group($"event:{eventId}")
                    .SendAsync("SeatsBooked", new { eventId, seatIds }, ct);
            }
        }
        catch
        {
            // Ignore malformed JSON or hub broadcast errors
        }
    }
}
