using TicketEngine.Application.DTOs;

namespace TicketEngine.Application.Interfaces;

public interface IBookingService
{
    Task<EventResponse> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<EventResponse>> GetAllEventsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SeatDto>> GetEventSeatsAsync(Guid eventId, CancellationToken ct = default);
    Task<BookingResult> HoldSeatAsync(HoldSeatRequest request, string userId, CancellationToken ct = default);
    Task<BookingResult> ReleaseSeatHoldAsync(ReleaseSeatHoldRequest request, string userId, CancellationToken ct = default);
    Task<BookingResult> ConfirmPaymentAsync(ConfirmPaymentRequest request, string userId, string idempotencyKey, CancellationToken ct = default);
    Task<BookingResult> BookSeatAsync(BookSeatRequest request, string userId, string idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<UserBookingDto>> GetUserBookingsAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlyList<AdminEventBookingDto>> GetEventBookingsForAdminAsync(Guid eventId, CancellationToken ct = default);
    Task<(BookingTicketPassDto? Pass, bool Forbidden)> GetBookingPassAsync(Guid bookingId, string userId, bool isAdmin, CancellationToken ct = default);
}

public interface IPdfTicketGenerator
{
    byte[] GenerateTicketPdf(BookingTicketPassDto pass);
}
