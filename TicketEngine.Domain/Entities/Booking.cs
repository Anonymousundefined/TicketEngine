namespace TicketEngine.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid SeatId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime BookedAtUtc { get; set; } = DateTime.UtcNow;

    public Seat Seat { get; set; } = null!;
}
