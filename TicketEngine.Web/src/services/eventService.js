import { httpRequest } from '../api/httpClient';

export const eventService = {
  getAllEvents: () => httpRequest('/api/events'),

  getEventSeats: (eventId) => httpRequest(`/api/events/${eventId}/seats`),

  createEvent: ({ title, venue, startsAtUtc, rows, seatsPerRow, basePrice }) =>
    httpRequest('/api/events', {
      method: 'POST',
      body: {
        title,
        venue,
        startsAtUtc,
        rows: Number(rows),
        seatsPerRow: Number(seatsPerRow),
        basePrice: Number(basePrice),
      },
    }),

  getEventBookingsManifest: (eventId) =>
    httpRequest(`/api/events/${eventId}/bookings`),
};
