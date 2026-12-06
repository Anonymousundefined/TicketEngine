using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.Infrastructure.Services;

public class BrevoEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private readonly string _senderEmail;
    private readonly string _senderName;

    public BrevoEmailSender(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["Brevo:ApiKey"];
        _senderEmail = config["Brevo:SenderEmail"] ?? "noreply@ticketengine.app";
        _senderName = config["Brevo:SenderName"] ?? "TicketEngine";
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public async Task SendOtpEmailAsync(string toEmail, string otpCode, CancellationToken ct = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Brevo API key is not configured.");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", _apiKey);
        request.Headers.Add("accept", "application/json");

        request.Content = JsonContent.Create(new
        {
            sender = new { name = _senderName, email = _senderEmail },
            to = new[] { new { email = toEmail } },
            subject = $"{otpCode} is your TicketEngine verification code",
            htmlContent = $@"
                <div style=""font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; max-width: 480px; margin: 0 auto; padding: 24px; background: #0f172a; color: #f8fafc; border-radius: 12px;"">
                    <h2 style=""margin: 0 0 12px; color: #818cf8;"">TicketEngine Verification</h2>
                    <p style=""color: #cbd5e1; font-size: 14px; line-height: 1.5;"">Use the 6-digit code below to verify your email address and complete your registration:</p>
                    <div style=""margin: 24px 0; padding: 16px; background: #1e293b; border: 1px solid #334155; border-radius: 8px; text-align: center; font-size: 32px; font-weight: 700; letter-spacing: 8px; color: #ffffff;"">{otpCode}</div>
                    <p style=""color: #94a3b8; font-size: 12px;"">This code expires in 5 minutes. If you did not request this, you can safely ignore this email.</p>
                </div>"
        });

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Failed to send verification email via Brevo ({(int)response.StatusCode}): {body}");
        }
    }

    public async Task SendBookingConfirmationAsync(BookingTicketEmailModel model, CancellationToken ct = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Brevo API key is not configured.");

        if (string.IsNullOrWhiteSpace(model.ToEmail))
            throw new InvalidOperationException("Recipient email is missing for booking confirmation.");

        var encodedName = WebUtility.HtmlEncode(model.CustomerName);
        var encodedTitle = WebUtility.HtmlEncode(model.EventTitle);
        var encodedVenue = WebUtility.HtmlEncode(model.Venue);
        var encodedSeats = WebUtility.HtmlEncode(string.Join(", ", model.SeatLabels));
        var encodedPayRef = WebUtility.HtmlEncode(model.PaymentReference);
        var primaryBookingId = model.BookingIds.FirstOrDefault();
        var ticketCode = primaryBookingId == Guid.Empty
            ? $"TE-{model.PaymentReference}"
            : $"TE-{primaryBookingId.ToString("N")[..8].ToUpperInvariant()}";
        var formattedDate = model.StartsAtUtc.ToString("ddd, MMM dd, yyyy · HH:mm 'UTC'");
        var formattedAmount = $"₹{model.TotalAmountPaid:0.00}";

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", _apiKey);
        request.Headers.Add("accept", "application/json");

        request.Content = JsonContent.Create(new
        {
            sender = new { name = _senderName, email = _senderEmail },
            to = new[] { new { name = model.CustomerName, email = model.ToEmail } },
            subject = $"Your TicketEngine Pass: {model.EventTitle} ({string.Join(", ", model.SeatLabels)})",
            htmlContent = $@"
                <div style=""font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; max-width: 560px; margin: 0 auto; padding: 24px; background: #090d16; color: #f8fafc;"">
                    <div style=""background: #0f172a; border: 1px solid #1e293b; border-radius: 16px; overflow: hidden;"">
                        <div style=""padding: 18px 24px; background: #111827; border-bottom: 1px dashed #334155;"">
                            <table width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"">
                                <tr>
                                    <td style=""font-size: 13px; font-weight: 800; letter-spacing: 1.5px; color: #818cf8;"">TICKETENGINE</td>
                                    <td align=""right"" style=""font-size: 12px; font-weight: 700; color: #34d399;"">CONFIRMED · {formattedAmount}</td>
                                </tr>
                            </table>
                        </div>
                        <div style=""padding: 24px;"">
                            <p style=""margin: 0 0 6px; font-size: 12px; color: #94a3b8;"">Hi {encodedName}, your seats are locked in.</p>
                            <h1 style=""margin: 0 0 8px; font-size: 22px; color: #ffffff;"">{encodedTitle}</h1>
                            <p style=""margin: 0 0 20px; font-size: 13px; color: #cbd5e1;"">{encodedVenue} · {formattedDate}</p>

                            <table width=""100%"" cellpadding=""10"" cellspacing=""0"" border=""0"" style=""background: #1e293b; border: 1px solid #334155; border-radius: 10px; font-size: 13px;"">
                                <tr>
                                    <td style=""color: #94a3b8; width: 38%;"">Seats</td>
                                    <td style=""color: #f8fafc; font-weight: 700;"">{encodedSeats}</td>
                                </tr>
                                <tr>
                                    <td style=""color: #94a3b8; border-top: 1px solid #334155;"">Total Paid</td>
                                    <td style=""color: #34d399; font-weight: 700; border-top: 1px solid #334155;"">{formattedAmount}</td>
                                </tr>
                                <tr>
                                    <td style=""color: #94a3b8; border-top: 1px solid #334155;"">Payment Ref</td>
                                    <td style=""color: #e2e8f0; border-top: 1px solid #334155;"">{encodedPayRef}</td>
                                </tr>
                                <tr>
                                    <td style=""color: #94a3b8; border-top: 1px solid #334155;"">Booking IDs</td>
                                    <td style=""color: #cbd5e1; font-size: 11px; border-top: 1px solid #334155;"">{string.Join(", ", model.BookingIds)}</td>
                                </tr>
                            </table>

                            <div style=""margin-top: 20px; padding: 14px; background: #111827; border: 1px solid #334155; border-radius: 10px; text-align: center;"">
                                <div style=""font-size: 11px; text-transform: uppercase; letter-spacing: 1px; color: #94a3b8;"">Gate Pass Code</div>
                                <div style=""margin-top: 4px; font-size: 20px; font-weight: 800; letter-spacing: 2px; color: #a5b4fc;"">{ticketCode}</div>
                            </div>
                        </div>
                    </div>
                </div>"
        });

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Failed to send booking confirmation email via Brevo ({(int)response.StatusCode}): {body}");
        }
    }
}
