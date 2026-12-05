using TicketEngine.Application.DTOs;

namespace TicketEngine.Application.Interfaces;

public interface IRazorpayPaymentService
{
    Task<CreateRazorpayOrderResponse> CreateOrderAsync(CreateRazorpayOrderRequest request, string userId, CancellationToken ct = default);
    Task<BookingResult> VerifyAndConfirmPaymentAsync(VerifyRazorpayPaymentRequest request, string userId, string idempotencyKey, CancellationToken ct = default);
}
