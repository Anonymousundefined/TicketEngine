import { httpRequest } from '../api/httpClient';

export const bookingService = {
  createRazorpayOrder: ({ eventId, seatIds }) =>
    httpRequest('/api/payments/create-order', {
      method: 'POST',
      body: { eventId, seatIds },
    }),

  verifyRazorpayPayment: ({
    eventId,
    seatIds,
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
        seatIds,
        razorpayOrderId,
        razorpayPaymentId,
        razorpaySignature,
      },
    }),

  releaseHold: ({ eventId, seatIds }) =>
    httpRequest('/api/bookings/release-hold', {
      method: 'POST',
      body: { eventId, seatIds },
    }),

  bookSeat: ({ eventId, seatIds, idempotencyKey }) =>
    httpRequest('/api/bookings', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: { eventId, seatIds },
    }),

  getMyBookings: () => httpRequest('/api/bookings/my'),
};
