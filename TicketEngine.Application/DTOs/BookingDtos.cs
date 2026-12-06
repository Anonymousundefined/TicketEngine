namespace TicketEngine.Application.DTOs;

public record CreateEventRequest(string Title, string Venue, DateTime StartsAtUtc, int Rows, int SeatsPerRow, decimal BasePrice);

public record EventResponse(Guid Id, string Title, string Venue, DateTime StartsAtUtc, int TotalSeats, int AvailableSeats);

public record SeatDto(Guid Id, string RowLabel, int SeatNumber, decimal Price, string Status);

// UserId is no longer passed in the body—it is extracted securely from the JWT token!
public record BookSeatRequest(Guid EventId, IReadOnlyList<Guid> SeatIds);

public record HoldSeatRequest(Guid EventId, IReadOnlyList<Guid> SeatIds);

public record HoldSeatResponse(
    Guid EventId,
    IReadOnlyList<Guid> SeatIds,
    string SeatLabel,
    decimal TotalAmount,
    DateTime HoldExpiresAtUtc
);

public record ReleaseSeatHoldRequest(Guid EventId, IReadOnlyList<Guid> SeatIds);

public record ConfirmPaymentRequest(
    Guid EventId,
    IReadOnlyList<Guid> SeatIds,
    string PaymentMethod,
    string? PaymentReference = null
);

public record BookingResponse(
    Guid BookingId,
    Guid EventId,
    IReadOnlyList<Guid> SeatIds,
    string SeatLabel,
    string UserId,
    decimal AmountPaid,
    DateTime BookedAtUtc,
    string? PaymentMethod = null,
    string? PaymentReference = null
);

public record BookingResult(int StatusCode, string JsonBody, bool IsDuplicate = false);

public record UserBookingDto(
    Guid BookingId,
    Guid EventId,
    string EventTitle,
    string Venue,
    DateTime StartsAtUtc,
    string RowLabel,
    int SeatNumber,
    decimal AmountPaid,
    DateTime BookedAtUtc
);

public record AdminEventBookingDto(
    Guid BookingId,
    string RowLabel,
    int SeatNumber,
    string CustomerName,
    string CustomerPhone,
    string CustomerEmail,
    decimal AmountPaid,
    DateTime BookedAtUtc
);
public record BookingTicketPassDto(
    Guid BookingId,
    Guid EventId,
    string EventTitle,
    string Venue,
    DateTime StartsAtUtc,
    string SeatLabel,
    decimal AmountPaid,
    string PaymentReference,
    DateTime BookedAtUtc,
    string HolderName,
    string HolderEmail,
    string PassCode
);
