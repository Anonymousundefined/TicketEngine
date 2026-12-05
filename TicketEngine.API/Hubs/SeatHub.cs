using Microsoft.AspNetCore.SignalR;

namespace TicketEngine.API.Hubs;

public sealed class SeatHub : Hub
{
    public Task JoinEvent(string eventId)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, $"event:{eventId}");
    }
}
