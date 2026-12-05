using TicketEngine.Application.DTOs;

namespace TicketEngine.Application.Interfaces;

public interface IAuthService
{
    Task<SendOtpResponse> SendOtpAsync(SendOtpRequest request, CancellationToken ct = default);
    Task<VerifyOtpResponse> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default);
    Task<SendOtpResponse> SendEmailOtpAsync(SendEmailOtpRequest request, CancellationToken ct = default);
    Task<VerifyEmailOtpResponse> VerifyEmailOtpAsync(VerifyEmailOtpRequest request, CancellationToken ct = default);
    Task<AuthResponse> CompleteRegistrationAsync(CompleteRegistrationRequest request, CancellationToken ct = default);
    Task<AuthResponse> CustomerLoginAsync(CustomerLoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> AdminLoginAsync(AdminLoginRequest request, CancellationToken ct = default);
    Task EnsureAdminSeededAsync(CancellationToken ct = default);
}
