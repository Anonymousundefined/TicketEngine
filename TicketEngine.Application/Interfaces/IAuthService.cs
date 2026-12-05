using TicketEngine.Application.DTOs;

namespace TicketEngine.Application.Interfaces;

public interface IAuthService
{
    Task<SendEmailOtpResponse> SendEmailOtpAsync(SendEmailOtpRequest request, CancellationToken ct = default);
    Task<VerifyEmailOtpResponse> VerifyEmailOtpAsync(VerifyEmailOtpRequest request, CancellationToken ct = default);
    Task<AuthResponse> CompleteRegistrationAsync(CompleteRegistrationRequest request, CancellationToken ct = default);
    Task<AuthResponse> CustomerLoginAsync(CustomerLoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> AdminLoginAsync(AdminLoginRequest request, CancellationToken ct = default);
    Task EnsureAdminSeededAsync(CancellationToken ct = default);
}
