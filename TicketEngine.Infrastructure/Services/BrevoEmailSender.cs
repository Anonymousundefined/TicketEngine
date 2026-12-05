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
}
