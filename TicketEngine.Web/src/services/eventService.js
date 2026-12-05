import { httpRequest } from '../api/httpClient';

export const eventService = {
  getAllEvents: () => httpRequest('/api/events'),

  getEventSeats: (eventId) => httpRequest(`/api/events/${eventId}/seats`),

  createEvent: ({ name, venue, startsAtUtc, totalSeats }) =>
    httpRequest('/api/events', {
      method: 'POST',
      body: { name, venue, startsAtUtc, totalSeats },
    }),

  getEventBookingsManifest: (eventId) =>
    httpRequest(`/api/events/${eventId}/bookings`),
};
