namespace TicketEngine.Application.DTOs;

public record CreateEventRequest(string Title, string Venue, DateTime StartsAtUtc, int Rows, int SeatsPerRow, decimal BasePrice);

public record EventResponse(Guid Id, string Title, string Venue, DateTime StartsAtUtc, int TotalSeats, int AvailableSeats);

public record SeatDto(Guid Id, string RowLabel, int SeatNumber, decimal Price, string Status);

public record BookSeatRequest(Guid EventId, Guid SeatId, string UserId);

public record BookingResponse(Guid BookingId, Guid EventId, Guid SeatId, string UserId, decimal AmountPaid, DateTime BookedAtUtc);

public record BookingResult(int StatusCode, string JsonBody, bool IsDuplicate = false);
