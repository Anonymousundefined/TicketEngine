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
downloadBookingPdf: async (bookingId, { timeoutMs = 15000 } = {}) => {
    const apiBase = import.meta.env.VITE_API_BASE_URL || 'https://ticketengine.onrender.com';
    const token = localStorage.getItem('te_token');
    const controller = new AbortController();
    const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

    const headers = {};
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }

    try {
      const response = await fetch(`${apiBase}/api/bookings/${bookingId}/pdf`, {
        method: 'GET',
        headers,
        signal: controller.signal,
      });

      if (!response.ok) {
        if (response.status === 401) {
          window.dispatchEvent(new Event('te:unauthorized'));
        }
        let message = `HTTP ${response.status} Error`;
        try {
          const errJson = await response.json();
          message = errJson?.error || errJson?.title || message;
        } catch {
          // ignore non-JSON error body
        }
        throw new Error(message);
      }

      return response.blob();
    } catch (err) {
      if (err.name === 'AbortError') {
        throw new Error('Download timed out. Please retry.');
      }
      throw err;
    } finally {
      clearTimeout(timeoutId);
    }
  },

};
