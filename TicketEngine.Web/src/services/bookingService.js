import { httpRequest } from '../api/httpClient';

export const bookingService = {
  bookSeat: ({ eventId, seatId, idempotencyKey }) =>
    httpRequest('/api/bookings', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: { eventId, seatId },
    }),

  getMyBookings: () => httpRequest('/api/bookings/my'),
};
