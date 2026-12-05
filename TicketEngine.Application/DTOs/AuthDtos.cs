namespace TicketEngine.Application.DTOs;

public record SendOtpRequest(string PhoneNumber);

public record SendOtpResponse(string Message, int ExpiresInSeconds, string? DemoOtp = null);

public record VerifyOtpRequest(string PhoneNumber, string Otp);

public record VerifyOtpResponse(
    bool IsExistingUser,
    string? RegistrationToken = null,
    AuthResponse? Auth = null
);

public record SendEmailOtpRequest(string Email);

public record VerifyEmailOtpRequest(string Email, string Otp);

public record VerifyEmailOtpResponse(string EmailVerificationToken);

public record CompleteRegistrationRequest(
    string RegistrationToken,
    string EmailVerificationToken,
    string FullName,
    string Email,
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
