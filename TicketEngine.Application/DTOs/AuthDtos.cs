namespace TicketEngine.Application.DTOs;

public record SendEmailOtpRequest(string Email);

public record SendEmailOtpResponse(string Message, int ExpiresInSeconds);

public record VerifyEmailOtpRequest(string Email, string Otp);

public record VerifyEmailOtpResponse(string EmailVerificationToken);

public record CompleteRegistrationRequest(
    string EmailVerificationToken,
    string FullName,
    string PhoneNumber,
    string Password
);

public record AdminLoginRequest(string Email, string Password);

public record AuthResponse(
    string AccessToken,
    Guid UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role
);

public record CustomerLoginRequest(string Email, string Password);
