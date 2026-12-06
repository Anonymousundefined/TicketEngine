namespace TicketEngine.Application.Interfaces;

public record BookingTicketEmailModel(
    string ToEmail,
    string CustomerName,
    string EventTitle,
    string Venue,
    DateTime StartsAtUtc,
    IReadOnlyList<string> SeatLabels,
    decimal TotalAmountPaid,
    string PaymentReference,
    IReadOnlyList<Guid> BookingIds,
    DateTime BookedAtUtc
);

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendOtpEmailAsync(string toEmail, string otpCode, CancellationToken ct = default);
    Task SendBookingConfirmationAsync(BookingTicketEmailModel model, CancellationToken ct = default);
}
