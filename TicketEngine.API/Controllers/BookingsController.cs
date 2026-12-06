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
public class BookingsController : ControllerBase
{
    private readonly IHubContext<SeatHub> _hubContext;
    private readonly IBookingService _bookingService;
    private readonly IPdfTicketGenerator _pdfTicketGenerator;

    public BookingsController(IBookingService bookingService, IHubContext<SeatHub> hubContext, IPdfTicketGenerator pdfTicketGenerator)
    {
        _bookingService = bookingService;
        _pdfTicketGenerator = pdfTicketGenerator;
        _hubContext = hubContext;
    }

    [HttpPost("hold")]
    public async Task<IActionResult> HoldSeat([FromBody] HoldSeatRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var result = await _bookingService.HoldSeatAsync(request, userId, ct);
        return new ContentResult
        {
            StatusCode = result.StatusCode,
            Content = result.JsonBody,
            ContentType = "application/json"
        };
    }

    [HttpPost("release-hold")]
    public async Task<IActionResult> ReleaseSeatHold([FromBody] ReleaseSeatHoldRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var result = await _bookingService.ReleaseSeatHoldAsync(request, userId, ct);
        return new ContentResult
        {
            StatusCode = result.StatusCode,
            Content = result.JsonBody,
            ContentType = "application/json"
        };
    }

    [HttpPost("confirm-payment")]
    public async Task<IActionResult> ConfirmPayment(
        [FromBody] ConfirmPaymentRequest request,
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

        var result = await _bookingService.ConfirmPaymentAsync(request, userId, idempotencyKey, ct);

        if (result.StatusCode is >= 200 and < 300)
        {
            await BroadcastSeatsBookedAsync(result.JsonBody, request.EventId, request.SeatIds?.FirstOrDefault(), ct);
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

    [HttpPost]
    public async Task<IActionResult> BookSeat(
        [FromBody] BookSeatRequest request,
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

        var result = await _bookingService.BookSeatAsync(request, userId, idempotencyKey, ct);

        if (result.StatusCode is >= 200 and < 300)
        {
            await BroadcastSeatsBookedAsync(result.JsonBody, request.EventId, request.SeatIds?.FirstOrDefault(), ct);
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

    [HttpGet("{bookingId:guid}/pdf")]
    public async Task<IActionResult> DownloadBookingPdf(Guid bookingId, CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var isAdmin = User.IsInRole("Admin") ||
                      string.Equals(User.FindFirstValue("role"), "Admin", StringComparison.OrdinalIgnoreCase);

        var (pass, forbidden) = await _bookingService.GetBookingPassAsync(bookingId, userId, isAdmin, ct);
        if (forbidden)
        {
            return Forbid();
        }

        if (pass is null)
        {
            return NotFound(new { error = "Booking not found." });
        }

        var pdfBytes = _pdfTicketGenerator.GenerateTicketPdf(pass);
        Response.Headers["Cache-Control"] = "no-store";
        return File(pdfBytes, "application/pdf", $"TicketEngine-Pass-{bookingId:N}.pdf");
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<UserBookingDto>>> GetMyBookings(CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var bookings = await _bookingService.GetUserBookingsAsync(userId, ct);
        return Ok(bookings);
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
