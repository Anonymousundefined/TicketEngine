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
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db)
    {
        _db = db;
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
        return await _db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAtUtc)
            .Select(e => new EventResponse(
                e.Id,
                e.Title,
                e.Venue,
                e.StartsAtUtc,
                e.TotalSeats,
                e.Seats.Count(s => s.Status == SeatStatus.Available)
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SeatDto>> GetEventSeatsAsync(Guid eventId, CancellationToken ct = default)
    {
        return await _db.Seats
            .AsNoTracking()
            .Where(s => s.EventId == eventId)
            .OrderBy(s => s.RowLabel)
            .ThenBy(s => s.SeatNumber)
            .Select(s => new SeatDto(s.Id, s.RowLabel, s.SeatNumber, s.Price, s.Status.ToString()))
            .ToListAsync(ct);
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

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        try
        {
            var seat = await _db.Seats
                .FromSql($"SELECT \"Id\", \"EventId\", \"HeldByUserId\", \"HoldExpiresAtUtc\", \"Price\", \"RowLabel\", \"SeatNumber\", \"Status\", xmin FROM \"Seats\" WHERE \"Id\" = {request.SeatId} AND \"EventId\" = {request.EventId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);

            if (seat is null)
            {
                return new BookingResult(404, JsonSerializer.Serialize(new { error = "Seat not found for this event." }));
            }

            if (seat.Status != SeatStatus.Available)
            {
                return new BookingResult(409, JsonSerializer.Serialize(new { error = "Seat is already booked or held." }));
            }

            seat.Status = SeatStatus.Booked;

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                EventId = request.EventId,
                SeatId = seat.Id,
                UserId = userId,
                AmountPaid = seat.Price,
                IdempotencyKey = idempotencyKey,
                BookedAtUtc = DateTime.UtcNow
            };

            var responseDto = new BookingResponse(
                booking.Id,
                booking.EventId,
                booking.SeatId,
                booking.UserId,
                booking.AmountPaid,
                booking.BookedAtUtc
            );

            var jsonBody = JsonSerializer.Serialize(responseDto);

            _db.Bookings.Add(booking);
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
}
