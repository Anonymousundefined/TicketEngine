using Microsoft.AspNetCore.Mvc;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public EventsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost]
    public async Task<ActionResult<EventResponse>> CreateEvent([FromBody] CreateEventRequest request, CancellationToken ct)
    {
        var result = await _bookingService.CreateEventAsync(request, ct);
        return CreatedAtAction(nameof(GetSeats), new { eventId = result.Id }, result);
    }

    [HttpGet("{eventId:guid}/seats")]
    public async Task<ActionResult<IReadOnlyList<SeatDto>>> GetSeats(Guid eventId, CancellationToken ct)
    {
        var seats = await _bookingService.GetEventSeatsAsync(eventId, ct);
        return Ok(seats);
    }
}
