using Microsoft.AspNetCore.Mvc;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    // Step 1A (Customer): Request 6-digit Mobile OTP
    [HttpPost("send-otp")]
    public async Task<ActionResult<SendOtpResponse>> SendOtp([FromBody] SendOtpRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.SendOtpAsync(request, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Step 1B (Customer): Verify Mobile OTP -> returns AuthResponse if existing user, or RegistrationToken if new
    [HttpPost("verify-otp")]
    public async Task<ActionResult<VerifyOtpResponse>> VerifyOtp([FromBody] VerifyOtpRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.VerifyOtpAsync(request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    // Step 2A (Customer): Send real 6-digit Email OTP via Brevo
    [HttpPost("send-email-otp")]
    public async Task<ActionResult<SendOtpResponse>> SendEmailOtp([FromBody] SendEmailOtpRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.SendEmailOtpAsync(request, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Step 2B (Customer): Verify Email OTP -> returns signed EmailVerificationToken
    [HttpPost("verify-email-otp")]
    public async Task<ActionResult<VerifyEmailOtpResponse>> VerifyEmailOtp([FromBody] VerifyEmailOtpRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.VerifyEmailOtpAsync(request, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    // Step 3 (Customer): Complete profile using BOTH verified Mobile & Email tokens
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> CompleteRegistration([FromBody] CompleteRegistrationRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.CompleteRegistrationAsync(request, ct);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is Microsoft.IdentityModel.Tokens.SecurityTokenException)
        {
            return Unauthorized(new { error = "Invalid or expired verification token. Please verify your phone and email again." });
        }
    }

    // Returning Customer Login: Email + Password
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> CustomerLogin([FromBody] CustomerLoginRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.CustomerLoginAsync(request, ct);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }

    // Separate Admin Login: Email + Password only
    [HttpPost("admin/login")]
    public async Task<ActionResult<AuthResponse>> AdminLogin([FromBody] AdminLoginRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _authService.AdminLoginAsync(request, ct);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { error = ex.Message });
        }
    }
}
