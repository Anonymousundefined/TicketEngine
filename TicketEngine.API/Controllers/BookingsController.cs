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
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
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

        var userId = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var result = await _bookingService.BookSeatAsync(request, userId, idempotencyKey, ct);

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

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<UserBookingDto>>> GetMyBookings(CancellationToken ct)
    {
        var userId = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var bookings = await _bookingService.GetUserBookingsAsync(userId, ct);
        return Ok(bookings);
    }
}
