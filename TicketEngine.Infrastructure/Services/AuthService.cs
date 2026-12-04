using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;
using TicketEngine.Domain.Entities;
using TicketEngine.Infrastructure.Persistence;

namespace TicketEngine.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<SendOtpResponse> SendOtpAsync(SendOtpRequest request, CancellationToken ct = default)
    {
        var phone = NormalizePhone(request.PhoneNumber);
        if (string.IsNullOrWhiteSpace(phone) || phone.Length < 10)
            throw new ArgumentException("Please provide a valid phone number (e.g., +919876543210).");

        // Invalidate any previous unverified OTPs for this phone
        var existingOtps = await _db.PhoneOtpVerifications
            .Where(p => p.PhoneNumber == phone && !p.IsVerified)
            .ToListAsync(ct);

        if (existingOtps.Count > 0)
            _db.PhoneOtpVerifications.RemoveRange(existingOtps);

        var otp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();

        var record = new PhoneOtpVerification
        {
            Id = Guid.NewGuid(),
            PhoneNumber = phone,
            OtpHash = BCrypt.Net.BCrypt.HashPassword(otp),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5),
            AttemptCount = 0,
            IsVerified = false
        };

        _db.PhoneOtpVerifications.Add(record);
        await _db.SaveChangesAsync(ct);

        // Return DemoOtp when DemoMode is enabled (default true for portfolio testing without paid SMS gateway)
        var demoMode = !string.Equals(_config["Otp:DemoMode"], "false", StringComparison.OrdinalIgnoreCase);
        return new SendOtpResponse(
            Message: "OTP sent successfully.",
            ExpiresInSeconds: 300,
            DemoOtp: demoMode ? otp : null
        );
    }

    public async Task<VerifyOtpResponse> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default)
    {
        var phone = NormalizePhone(request.PhoneNumber);
        var record = await _db.PhoneOtpVerifications
            .Where(p => p.PhoneNumber == phone && !p.IsVerified)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (record is null || record.ExpiresAtUtc < DateTime.UtcNow)
            throw new InvalidOperationException("OTP expired or not requested. Please request a new OTP.");

        if (record.AttemptCount >= 3)
            throw new InvalidOperationException("Maximum OTP verification attempts exceeded. Please request a new OTP.");

        record.AttemptCount++;

        if (!BCrypt.Net.BCrypt.Verify(request.Otp.Trim(), record.OtpHash))
        {
            await _db.SaveChangesAsync(ct);
            throw new UnauthorizedAccessException("Invalid OTP code.");
        }

        record.IsVerified = true;
        await _db.SaveChangesAsync(ct);

        // If user already exists, log them in directly
        var existingUser = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);

        if (existingUser is not null)
        {
            return new VerifyOtpResponse(
                IsExistingUser: true,
                Auth: BuildAuthResponse(existingUser)
            );
        }

        // Otherwise, issue a short-lived 10-minute RegistrationToken proving phone ownership
        var regToken = GenerateRegistrationToken(phone);
        return new VerifyOtpResponse(
            IsExistingUser: false,
            RegistrationToken: regToken
        );
    }

    public async Task<AuthResponse> CompleteRegistrationAsync(CompleteRegistrationRequest request, CancellationToken ct = default)
    {
        var verifiedPhone = ValidateRegistrationToken(request.RegistrationToken);

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length < 6)
        {
            throw new ArgumentException("Full name, valid email, and password (min 6 characters) are required.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var exists = await _db.Users.AnyAsync(
            u => u.PhoneNumber == verifiedPhone || u.Email == normalizedEmail, ct);

        if (exists)
            throw new InvalidOperationException("An account with this phone number or email already exists.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            PhoneNumber = verifiedPhone,
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "Customer",
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> CustomerLoginAsync(CustomerLoginRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Email == normalizedEmail && u.Role == "Customer", ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid email or password.");

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> AdminLoginAsync(AdminLoginRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Email == normalizedEmail && u.Role == "Admin", ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid admin credentials.");

        return BuildAuthResponse(user);
    }

    public async Task EnsureAdminSeededAsync(CancellationToken ct = default)
    {
        var adminEmail = (_config["AdminSeed:Email"] ?? "admin@ticketengine.com").Trim().ToLowerInvariant();
        var adminPassword = _config["AdminSeed:Password"] ?? "Admin@12345";

        var exists = await _db.Users.AnyAsync(u => u.Email == adminEmail, ct);
        if (exists) return;

        var admin = new User
        {
            Id = Guid.NewGuid(),
            FullName = "System Administrator",
            PhoneNumber = "+910000000000",
            Email = adminEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            Role = "Admin",
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Users.Add(admin);
        await _db.SaveChangesAsync(ct);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var key = GetSigningKey();
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("name", user.FullName),
            new Claim("phone", user.PhoneNumber),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "TicketEngine",
            audience: _config["Jwt:Audience"] ?? "TicketEngineUsers",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds
        );

        var jwt = new JwtSecurityTokenHandler().WriteToken(token);
        return new AuthResponse(jwt, user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role);
    }

    private string GenerateRegistrationToken(string phoneNumber)
    {
        var key = GetSigningKey();
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("phone", phoneNumber),
            new Claim("purpose", "phone_registration")
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "TicketEngine",
            audience: _config["Jwt:Audience"] ?? "TicketEngineUsers",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string ValidateRegistrationToken(string registrationToken)
    {
        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _config["Jwt:Issuer"] ?? "TicketEngine",
            ValidateAudience = true,
            ValidAudience = _config["Jwt:Audience"] ?? "TicketEngineUsers",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = GetSigningKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        var principal = handler.ValidateToken(registrationToken, parameters, out _);
        var purpose = principal.FindFirst("purpose")?.Value;
        var phone = principal.FindFirst("phone")?.Value;

        if (purpose != "phone_registration" || string.IsNullOrWhiteSpace(phone))
            throw new UnauthorizedAccessException("Invalid registration token.");

        return phone;
    }

    private SymmetricSecurityKey GetSigningKey()
    {
        var secret = _config["Jwt:SecretKey"] ?? "TicketEngine_SuperSecret_ProductionKey_2026_ChangeMe!";
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    private static string NormalizePhone(string phone)
    {
        var cleaned = new string(phone.Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (!cleaned.StartsWith('+') && cleaned.Length == 10)
            cleaned = "+91" + cleaned;
        return cleaned;
    }
}
