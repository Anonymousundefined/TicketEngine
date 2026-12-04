using TicketEngine.Domain.Enums;

namespace TicketEngine.Domain.Entities;

public class Seat
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public decimal Price { get; set; }
    public SeatStatus Status { get; set; } = SeatStatus.Available;
    public DateTime? HoldExpiresAtUtc { get; set; }
    public string? HeldByUserId { get; set; }

    // PostgreSQL system column (xmin) used as an optimistic concurrency token
    public uint RowVersion { get; set; }

    public Event Event { get; set; } = null!;
}
