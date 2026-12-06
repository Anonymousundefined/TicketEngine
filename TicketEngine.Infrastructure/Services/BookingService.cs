using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;
using TicketEngine.Domain.Entities;
using TicketEngine.Domain.Enums;
using TicketEngine.Infrastructure.Persistence;

namespace TicketEngine.Infrastructure.Services;

public class BookingService : IBookingService
{
    private static readonly TimeSpan SeatHoldDuration = TimeSpan.FromMinutes(5);
    private static readonly HashSet<string> SupportedPaymentMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "UPI",
        "Card",
        "NetBanking",
        "Razorpay"
    };

    private readonly AppDbContext _db;
    private readonly OutboxQueue _outboxQueue;

    public BookingService(AppDbContext db, OutboxQueue outboxQueue)
    {
        _db = db;
        _outboxQueue = outboxQueue;
    }

    public async Task<EventResponse> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Venue = request.Venue,
            StartsAtUtc = DateTime.SpecifyKind(request.StartsAtUtc, DateTimeKind.Utc),
            TotalSeats = request.Rows * request.SeatsPerRow
        };

        var seats = new List<Seat>(ev.TotalSeats);
        for (int r = 0; r < request.Rows; r++)
        {
            var rowLabel = ((char)('A' + r)).ToString();
            for (int s = 1; s <= request.SeatsPerRow; s++)
            {
                seats.Add(new Seat
                {
                    Id = Guid.NewGuid(),
                    EventId = ev.Id,
                    RowLabel = rowLabel,
                    SeatNumber = s,
                    Price = request.BasePrice,
                    Status = SeatStatus.Available
                });
            }
        }

        _db.Events.Add(ev);
        _db.Seats.AddRange(seats);
        await _db.SaveChangesAsync(ct);

        return new EventResponse(ev.Id, ev.Title, ev.Venue, ev.StartsAtUtc, ev.TotalSeats, ev.TotalSeats);
    }

    public async Task<IReadOnlyList<EventResponse>> GetAllEventsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAtUtc)
            .Select(e => new EventResponse(
                e.Id,
                e.Title,
                e.Venue,
                e.StartsAtUtc,
                e.TotalSeats,
                e.Seats.Count(s =>
                    s.Status == SeatStatus.Available ||
                    (s.Status == SeatStatus.Held && (!s.HoldExpiresAtUtc.HasValue || s.HoldExpiresAtUtc <= now)))
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SeatDto>> GetEventSeatsAsync(Guid eventId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await _db.Seats
            .AsNoTracking()
            .Where(s => s.EventId == eventId)
            .OrderBy(s => s.RowLabel)
            .ThenBy(s => s.SeatNumber)
            .Select(s => new SeatDto(
                s.Id,
                s.RowLabel,
                s.SeatNumber,
                s.Price,
                (s.Status == SeatStatus.Held && (!s.HoldExpiresAtUtc.HasValue || s.HoldExpiresAtUtc <= now))
                    ? SeatStatus.Available.ToString()
                    : s.Status.ToString()
            ))
            .ToListAsync(ct);
    }

    public async Task<BookingResult> HoldSeatAsync(HoldSeatRequest request, string userId, CancellationToken ct = default)
    {
        var orderedSeatIds = NormalizeSeatIds(request.SeatIds);
        if (orderedSeatIds.Count == 0)
        {
            return new BookingResult(400, JsonSerializer.Serialize(new { error = "At least one seat ID is required." }));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow;
            var expiresAt = now.Add(SeatHoldDuration);
            var lockedSeats = new List<Seat>(orderedSeatIds.Count);

            foreach (var seatId in orderedSeatIds)
            {
                var seat = await LockSeatRowAsync(request.EventId, seatId, ct);
                if (seat is null)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(404, JsonSerializer.Serialize(new { error = "One or more selected seats were not found for this event." }));
                }

                if (seat.Status == SeatStatus.Booked)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} is already booked." }));
                }

                var isHeldBySomeoneElse =
                    seat.Status == SeatStatus.Held &&
                    seat.HoldExpiresAtUtc.HasValue &&
                    seat.HoldExpiresAtUtc > now &&
                    !string.Equals(seat.HeldByUserId, userId, StringComparison.Ordinal);

                if (isHeldBySomeoneElse)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} is currently held by another user." }));
                }

                lockedSeats.Add(seat);
            }

            foreach (var seat in lockedSeats)
            {
                seat.Status = SeatStatus.Held;
                seat.HeldByUserId = userId;
                seat.HoldExpiresAtUtc = expiresAt;
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var payload = new HoldSeatResponse(
                EventId: request.EventId,
                SeatIds: lockedSeats.Select(s => s.Id).ToList(),
                SeatLabel: FormatSeatLabels(lockedSeats),
                TotalAmount: lockedSeats.Sum(s => s.Price),
                HoldExpiresAtUtc: expiresAt
            );

            return new BookingResult(200, JsonSerializer.Serialize(payload));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            return new BookingResult(409, JsonSerializer.Serialize(new { error = "Concurrent seat hold conflict." }));
        }
    }

    public async Task<BookingResult> ReleaseSeatHoldAsync(ReleaseSeatHoldRequest request, string userId, CancellationToken ct = default)
    {
        var orderedSeatIds = NormalizeSeatIds(request.SeatIds);
        if (orderedSeatIds.Count == 0)
        {
            return new BookingResult(200, JsonSerializer.Serialize(new { released = true }));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var anyReleased = false;
            foreach (var seatId in orderedSeatIds)
            {
                var seat = await LockSeatRowAsync(request.EventId, seatId, ct);
                if (seat is not null &&
                    seat.Status == SeatStatus.Held &&
                    string.Equals(seat.HeldByUserId, userId, StringComparison.Ordinal))
                {
                    seat.Status = SeatStatus.Available;
                    seat.HeldByUserId = null;
                    seat.HoldExpiresAtUtc = null;
                    anyReleased = true;
                }
            }

            if (anyReleased)
            {
                await _db.SaveChangesAsync(ct);
            }

            await transaction.CommitAsync(ct);
            return new BookingResult(200, JsonSerializer.Serialize(new { released = true }));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            return new BookingResult(409, JsonSerializer.Serialize(new { error = "Could not release seat hold." }));
        }
    }

    public async Task<BookingResult> ConfirmPaymentAsync(
        ConfirmPaymentRequest request,
        string userId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var existingRecord = await _db.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Key == idempotencyKey, ct);

        if (existingRecord is not null)
        {
            return new BookingResult(existingRecord.StatusCode, existingRecord.ResponseBody, IsDuplicate: true);
        }

        var orderedSeatIds = NormalizeSeatIds(request.SeatIds);
        if (orderedSeatIds.Count == 0)
        {
            return new BookingResult(400, JsonSerializer.Serialize(new { error = "At least one seat ID is required." }));
        }

        var normalizedMethod = string.IsNullOrWhiteSpace(request.PaymentMethod)
            ? "UPI"
            : request.PaymentMethod.Trim();

        if (!SupportedPaymentMethods.Contains(normalizedMethod))
        {
            return new BookingResult(400, JsonSerializer.Serialize(new { error = "Unsupported payment method. Use UPI, Card, or NetBanking." }));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow;
            var seatsToBook = new List<Seat>(orderedSeatIds.Count);

            foreach (var seatId in orderedSeatIds)
            {
                var seat = await LockSeatRowAsync(request.EventId, seatId, ct);
                if (seat is null)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(404, JsonSerializer.Serialize(new { error = "One or more seats were not found for this event." }));
                }

                if (seat.Status == SeatStatus.Booked)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} is already booked." }));
                }

                var holdActive =
                    seat.Status == SeatStatus.Held &&
                    seat.HoldExpiresAtUtc.HasValue &&
                    seat.HoldExpiresAtUtc > now;

                if (!holdActive)
                {
                    seat.Status = SeatStatus.Available;
                    seat.HeldByUserId = null;
                    seat.HoldExpiresAtUtc = null;
                    await _db.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);

                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} hold expired. Please select your seats again." }));
                }

                if (!string.Equals(seat.HeldByUserId, userId, StringComparison.Ordinal))
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} is held by another session." }));
                }

                seatsToBook.Add(seat);
            }

            var paymentRef = string.IsNullOrWhiteSpace(request.PaymentReference)
                ? $"PAY-{RandomNumberGenerator.GetInt32(100000, 999999)}"
                : request.PaymentReference.Trim();

            var bookedAtUtc = DateTime.UtcNow;
            var bookings = new List<Booking>(seatsToBook.Count);

            foreach (var seat in seatsToBook)
            {
                seat.Status = SeatStatus.Booked;
                seat.HeldByUserId = null;
                seat.HoldExpiresAtUtc = null;

                bookings.Add(new Booking
                {
                    Id = Guid.NewGuid(),
                    EventId = request.EventId,
                    SeatId = seat.Id,
                    UserId = userId,
                    AmountPaid = seat.Price,
                    IdempotencyKey = $"{idempotencyKey}:{seat.Id}",
                    BookedAtUtc = bookedAtUtc
                });
            }

            var ev = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == request.EventId, ct);

            var buyer = Guid.TryParse(userId, out var parsedUserId)
                ? await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == parsedUserId, ct)
                : null;

            var formattedSeats = FormatSeatLabels(seatsToBook);
            var seatLabelsList = seatsToBook
                .Select(s => $"{s.RowLabel}{s.SeatNumber}")
                .ToList();

            var totalAmountPaid = seatsToBook.Sum(s => s.Price);
            var responseDto = new BookingResponse(
                BookingId: bookings[0].Id,
                EventId: request.EventId,
                SeatIds: seatsToBook.Select(s => s.Id).ToList(),
                SeatLabel: formattedSeats,
                UserId: userId,
                AmountPaid: totalAmountPaid,
                BookedAtUtc: bookedAtUtc,
                PaymentMethod: normalizedMethod,
                PaymentReference: paymentRef
            );

            var jsonBody = JsonSerializer.Serialize(responseDto);

            _db.Bookings.AddRange(bookings);
            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Key = idempotencyKey,
                StatusCode = 201,
                ResponseBody = jsonBody
            });

            OutboxMessage? outboxMessage = null;
            if (buyer is not null && !string.IsNullOrWhiteSpace(buyer.Email))
            {
                var emailModel = new BookingTicketEmailModel(
                    ToEmail: buyer.Email,
                    CustomerName: buyer.FullName,
                    EventTitle: ev?.Title ?? "Event Pass",
                    Venue: ev?.Venue ?? "Venue TBA",
                    StartsAtUtc: ev?.StartsAtUtc ?? bookedAtUtc,
                    SeatLabels: seatLabelsList,
                    TotalAmountPaid: totalAmountPaid,
                    PaymentReference: paymentRef,
                    BookingIds: bookings.Select(b => b.Id).ToList(),
                    BookedAtUtc: bookedAtUtc
                );

                outboxMessage = new OutboxMessage
                {
                    EventType = "BookingConfirmed",
                    PayloadJson = JsonSerializer.Serialize(emailModel),
                    Status = "Pending"
                };

                _db.OutboxMessages.Add(outboxMessage);
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            if (outboxMessage is not null)
            {
                _outboxQueue.TryEnqueue(outboxMessage.Id);
            }

            return new BookingResult(201, jsonBody);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);

            var replay = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Key == idempotencyKey, ct);

            if (replay is not null)
            {
                return new BookingResult(replay.StatusCode, replay.ResponseBody, IsDuplicate: true);
            }

            return new BookingResult(409, JsonSerializer.Serialize(new { error = "Concurrent booking conflict." }));
        }
    }

    public async Task<BookingResult> BookSeatAsync(BookSeatRequest request, string userId, string idempotencyKey, CancellationToken ct = default)
    {
        var existingRecord = await _db.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Key == idempotencyKey, ct);

        if (existingRecord is not null)
        {
            return new BookingResult(existingRecord.StatusCode, existingRecord.ResponseBody, IsDuplicate: true);
        }

        var orderedSeatIds = NormalizeSeatIds(request.SeatIds);
        if (orderedSeatIds.Count == 0)
        {
            return new BookingResult(400, JsonSerializer.Serialize(new { error = "At least one seat ID is required." }));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var now = DateTime.UtcNow;
            var seatsToBook = new List<Seat>(orderedSeatIds.Count);

            foreach (var seatId in orderedSeatIds)
            {
                var seat = await LockSeatRowAsync(request.EventId, seatId, ct);
                if (seat is null)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(404, JsonSerializer.Serialize(new { error = "One or more seats were not found for this event." }));
                }

                var isActivelyHeldByOther =
                    seat.Status == SeatStatus.Held &&
                    seat.HoldExpiresAtUtc.HasValue &&
                    seat.HoldExpiresAtUtc > now &&
                    !string.Equals(seat.HeldByUserId, userId, StringComparison.Ordinal);

                if (seat.Status == SeatStatus.Booked || isActivelyHeldByOther)
                {
                    await transaction.RollbackAsync(ct);
                    return new BookingResult(409, JsonSerializer.Serialize(new { error = $"Seat {seat.RowLabel}{seat.SeatNumber} is already booked or held." }));
                }

                seatsToBook.Add(seat);
            }

            var bookedAtUtc = DateTime.UtcNow;
            var bookings = new List<Booking>(seatsToBook.Count);

            foreach (var seat in seatsToBook)
            {
                seat.Status = SeatStatus.Booked;
                seat.HeldByUserId = null;
                seat.HoldExpiresAtUtc = null;

                bookings.Add(new Booking
                {
                    Id = Guid.NewGuid(),
                    EventId = request.EventId,
                    SeatId = seat.Id,
                    UserId = userId,
                    AmountPaid = seat.Price,
                    IdempotencyKey = $"{idempotencyKey}:{seat.Id}",
                    BookedAtUtc = bookedAtUtc
                });
            }

            var responseDto = new BookingResponse(
                BookingId: bookings[0].Id,
                EventId: request.EventId,
                SeatIds: seatsToBook.Select(s => s.Id).ToList(),
                SeatLabel: FormatSeatLabels(seatsToBook),
                UserId: userId,
                AmountPaid: seatsToBook.Sum(s => s.Price),
                BookedAtUtc: bookedAtUtc
            );

            var jsonBody = JsonSerializer.Serialize(responseDto);

            _db.Bookings.AddRange(bookings);
            _db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                Key = idempotencyKey,
                StatusCode = 201,
                ResponseBody = jsonBody
            });

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new BookingResult(201, jsonBody);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);

            var replay = await _db.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Key == idempotencyKey, ct);

            if (replay is not null)
            {
                return new BookingResult(replay.StatusCode, replay.ResponseBody, IsDuplicate: true);
            }

            return new BookingResult(409, JsonSerializer.Serialize(new { error = "Concurrent booking conflict." }));
        }
    }

    public async Task<(BookingTicketPassDto? Pass, bool Forbidden)> GetBookingPassAsync(
        Guid bookingId,
        string userId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);

        if (booking is null)
            return (null, false);

        if (!isAdmin && !string.Equals(booking.UserId, userId, StringComparison.Ordinal))
            return (null, true);

        var seat = await _db.Seats
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == booking.SeatId, ct);

        var ev = await _db.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == booking.EventId, ct);

        var user = Guid.TryParse(booking.UserId, out var parsedUid)
            ? await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == parsedUid, ct)
            : null;

        var seatLabel = seat is not null ? $"{seat.RowLabel}{seat.SeatNumber}" : booking.SeatId.ToString()[..8];
        var passCode = $"TE-{booking.Id.ToString("N")[..8].ToUpperInvariant()}";

        var pass = new BookingTicketPassDto(
            BookingId: booking.Id,
            EventId: booking.EventId,
            EventTitle: ev?.Title ?? "Event",
            Venue: ev?.Venue ?? "Venue",
            StartsAtUtc: ev?.StartsAtUtc ?? booking.BookedAtUtc,
            SeatLabel: seatLabel,
            AmountPaid: booking.AmountPaid,
            PaymentReference: booking.IdempotencyKey,
            BookedAtUtc: booking.BookedAtUtc,
            HolderName: user?.FullName ?? "Ticket Holder",
            HolderEmail: user?.Email ?? string.Empty,
            PassCode: passCode
        );

        return (pass, false);
    }

    public async Task<IReadOnlyList<UserBookingDto>> GetUserBookingsAsync(string userId, CancellationToken ct = default)
    {
        return await _db.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookedAtUtc)
            .Select(b => new UserBookingDto(
                b.Id,
                b.EventId,
                b.Seat.Event.Title,
                b.Seat.Event.Venue,
                b.Seat.Event.StartsAtUtc,
                b.Seat.RowLabel,
                b.Seat.SeatNumber,
                b.AmountPaid,
                b.BookedAtUtc
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AdminEventBookingDto>> GetEventBookingsForAdminAsync(Guid eventId, CancellationToken ct = default)
    {
        var query = from b in _db.Bookings.AsNoTracking()
                    join s in _db.Seats.AsNoTracking() on b.SeatId equals s.Id
                    join u in _db.Users.AsNoTracking() on b.UserId equals u.Id.ToString() into userGroup
                    from user in userGroup.DefaultIfEmpty()
                    where b.EventId == eventId
                    orderby b.BookedAtUtc descending
                    select new AdminEventBookingDto(
                        b.Id,
                        s.RowLabel,
                        s.SeatNumber,
                        user != null ? user.FullName : "Guest / Legacy User",
                        user != null ? user.PhoneNumber : "-",
                        user != null ? user.Email : b.UserId,
                        b.AmountPaid,
                        b.BookedAtUtc
                    );

        return await query.ToListAsync(ct);
    }

    private static List<Guid> NormalizeSeatIds(IReadOnlyList<Guid>? seatIds) =>
        seatIds is null
            ? []
            : seatIds.Where(id => id != Guid.Empty).Distinct().OrderBy(id => id).ToList();

    private static string FormatSeatLabels(IEnumerable<Seat> seats) =>
        string.Join(", ", seats.Select(s => $"{s.RowLabel}{s.SeatNumber}"));

    private Task<Seat?> LockSeatRowAsync(Guid eventId, Guid seatId, CancellationToken ct)
    {
        return _db.Seats
            .FromSql($"SELECT \"Id\", \"EventId\", \"HeldByUserId\", \"HoldExpiresAtUtc\", \"Price\", \"RowLabel\", \"SeatNumber\", \"Status\", xmin FROM \"Seats\" WHERE \"Id\" = {seatId} AND \"EventId\" = {eventId} FOR UPDATE")
            .FirstOrDefaultAsync(ct);
    }
}
