import { httpRequest } from '../api/httpClient';

export const bookingService = {
  holdSeat: ({ eventId, seatId }) =>
    httpRequest('/api/bookings/hold', {
      method: 'POST',
      body: { eventId, seatId },
    }),

  releaseHold: ({ eventId, seatId }) =>
    httpRequest('/api/bookings/release-hold', {
      method: 'POST',
      body: { eventId, seatId },
    }),

  confirmPayment: ({ eventId, seatId, paymentMethod, paymentReference, idempotencyKey }) =>
    httpRequest('/api/bookings/confirm-payment', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: { eventId, seatId, paymentMethod, paymentReference },
    }),

  bookSeat: ({ eventId, seatId, idempotencyKey }) =>
    httpRequest('/api/bookings', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: { eventId, seatId },
    }),

  getMyBookings: () => httpRequest('/api/bookings/my'),
};
