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
        IReadOnlyList<Guid>? SeatIds,
        Guid? PreviousSeatId,
        IReadOnlyList<Guid>? PreviousSeatIds,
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

        var activeSeatIds = new HashSet<Guid>();
        if (request.SeatIds is not null)
        {
            foreach (var id in request.SeatIds)
            {
                if (id != Guid.Empty)
                    activeSeatIds.Add(id);
            }
        }
        if (request.SeatId.HasValue && request.SeatId.Value != Guid.Empty)
        {
            activeSeatIds.Add(request.SeatId.Value);
        }

        var seatsToClear = new HashSet<Guid>();
        if (request.PreviousSeatIds is not null)
        {
            foreach (var id in request.PreviousSeatIds)
            {
                if (id != Guid.Empty && !activeSeatIds.Contains(id))
                    seatsToClear.Add(id);
            }
        }
        if (request.PreviousSeatId.HasValue &&
            request.PreviousSeatId.Value != Guid.Empty &&
            !activeSeatIds.Contains(request.PreviousSeatId.Value))
        {
            seatsToClear.Add(request.PreviousSeatId.Value);
        }

        foreach (var seatId in seatsToClear)
        {
            _presence.ClearSessionSeat(request.EventId, seatId, sessionKey);
        }

        foreach (var seatId in activeSeatIds)
        {
            _presence.Touch(request.EventId, seatId, sessionKey);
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
