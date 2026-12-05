import { httpRequest } from '../api/httpClient';

export const bookingService = {
  createRazorpayOrder: ({ eventId, seatId }) =>
    httpRequest('/api/payments/create-order', {
      method: 'POST',
      body: { eventId, seatId },
    }),

  verifyRazorpayPayment: ({
    eventId,
    seatId,
    razorpayOrderId,
    razorpayPaymentId,
    razorpaySignature,
    idempotencyKey,
  }) =>
    httpRequest('/api/payments/verify', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: {
        eventId,
        seatId,
        razorpayOrderId,
        razorpayPaymentId,
        razorpaySignature,
      },
    }),

  releaseHold: ({ eventId, seatId }) =>
    httpRequest('/api/bookings/release-hold', {
      method: 'POST',
      body: { eventId, seatId },
    }),

  bookSeat: ({ eventId, seatId, idempotencyKey }) =>
    httpRequest('/api/bookings', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: { eventId, seatId },
    }),

  getMyBookings: () => httpRequest('/api/bookings/my'),
};
