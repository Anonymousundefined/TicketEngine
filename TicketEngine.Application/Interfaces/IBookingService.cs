using TicketEngine.Application.DTOs;

namespace TicketEngine.Application.Interfaces;

public interface IBookingService
{
    Task<EventResponse> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SeatDto>> GetEventSeatsAsync(Guid eventId, CancellationToken ct = default);
    Task<BookingResult> BookSeatAsync(BookSeatRequest request, string idempotencyKey, CancellationToken ct = default);
}
