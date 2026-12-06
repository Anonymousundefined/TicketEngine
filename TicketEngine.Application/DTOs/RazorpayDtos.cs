namespace TicketEngine.Application.DTOs;

public record CreateRazorpayOrderRequest(Guid EventId, IReadOnlyList<Guid> SeatIds);

public record CreateRazorpayOrderResponse(
    string OrderId,
    string KeyId,
    int AmountInPaise,
    string Currency,
    Guid EventId,
    IReadOnlyList<Guid> SeatIds,
    string SeatLabel,
    DateTime HoldExpiresAtUtc
);

public record VerifyRazorpayPaymentRequest(
    Guid EventId,
    IReadOnlyList<Guid> SeatIds,
    string RazorpayOrderId,
    string RazorpayPaymentId,
    string RazorpaySignature
);
