using Microsoft.AspNetCore.Mvc;
using TicketEngine.Infrastructure.Services;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/seat-presence")]
public sealed class SeatPresenceController : ControllerBase
{
    private readonly SeatPresenceService _presence;

    public SeatPresenceController(SeatPresenceService presence)
    {
        _presence = presence;
    }

    public sealed record SeatHeartbeatRequest(
        Guid EventId,
        Guid? SeatId,
        Guid? PreviousSeatId,
        string SessionId
    );

    [HttpPost("heartbeat")]
    public IActionResult Heartbeat([FromBody] SeatHeartbeatRequest request)
    {
        if (request.EventId == Guid.Empty || string.IsNullOrWhiteSpace(request.SessionId))
            return BadRequest(new { error = "EventId and SessionId are required." });

        var sessionKey = request.SessionId.Trim();
        if (sessionKey.Length > 64)
            sessionKey = sessionKey[..64];

        if (request.PreviousSeatId.HasValue &&
            request.PreviousSeatId.Value != Guid.Empty &&
            request.PreviousSeatId != request.SeatId)
        {
            _presence.ClearSessionSeat(request.EventId, request.PreviousSeatId.Value, sessionKey);
        }

        if (request.SeatId.HasValue && request.SeatId.Value != Guid.Empty)
        {
            _presence.Touch(request.EventId, request.SeatId.Value, sessionKey);
        }

        return Ok(new { counts = _presence.GetCountsForEvent(request.EventId) });
    }

    [HttpGet("{eventId:guid}")]
    public IActionResult GetEventPresence(Guid eventId)
    {
        if (eventId == Guid.Empty)
            return BadRequest(new { error = "Invalid eventId." });

        return Ok(new { counts = _presence.GetCountsForEvent(eventId) });
    }
}
