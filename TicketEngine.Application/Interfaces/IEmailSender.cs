namespace TicketEngine.Application.Interfaces;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendOtpEmailAsync(string toEmail, string otpCode, CancellationToken ct = default);
}
