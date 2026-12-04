using Microsoft.AspNetCore.Mvc;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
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

        var result = await _bookingService.BookSeatAsync(request, idempotencyKey, ct);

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
}
