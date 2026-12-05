namespace TicketEngine.Application.DTOs;

public record CreateRazorpayOrderRequest(Guid EventId, Guid SeatId);

public record CreateRazorpayOrderResponse(
    string OrderId,
    string KeyId,
    int AmountInPaise,
    string Currency,
    Guid EventId,
    Guid SeatId,
    string SeatLabel,
    DateTime HoldExpiresAtUtc
);

public record VerifyRazorpayPaymentRequest(
    Guid EventId,
    Guid SeatId,
    string RazorpayOrderId,
    string RazorpayPaymentId,
    string RazorpaySignature
);
