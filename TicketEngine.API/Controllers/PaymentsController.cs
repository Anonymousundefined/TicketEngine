using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IRazorpayPaymentService _razorpayService;

    public PaymentsController(IRazorpayPaymentService razorpayService)
    {
        _razorpayService = razorpayService;
    }

    [HttpPost("create-order")]
    public async Task<ActionResult<CreateRazorpayOrderResponse>> CreateOrder(
        [FromBody] CreateRazorpayOrderRequest request,
        CancellationToken ct)
    {
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        try
        {
            var order = await _razorpayService.CreateOrderAsync(request, userId, ct);
            return Ok(order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyPayment(
        [FromBody] VerifyRazorpayPaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new { error = "Idempotency-Key header is required." });
        }

        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "Invalid user token." });
        }

        var result = await _razorpayService.VerifyAndConfirmPaymentAsync(request, userId, idempotencyKey, ct);

        if (result.IsDuplicate)
        {
            Response.Headers["X-Idempotent-Replay"] = "true";
        }

        return new ContentResult
        {
            StatusCode = result.StatusCode,
            Content = result.JsonBody,
            ContentType = "application/json"
        };
    }

    private string? GetUserId() =>
        User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
}
