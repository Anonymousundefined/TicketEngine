import { useState, useEffect, useCallback } from 'react';
import { eventService } from '../services/eventService';

export function useEvents() {
  const [events, setEvents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchEvents = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await eventService.getAllEvents();
      setEvents(res.data || []);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchEvents();
  }, [fetchEvents]);

  return { events, loading, error, refetch: fetchEvents };
}

export function useEventSeatMap(eventId) {
  const [eventInfo, setEventInfo] = useState(null);
  const [seats, setSeats] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchSeatMap = useCallback(async () => {
    if (!eventId) return;
    setLoading(true);
    setError('');
    try {
      const [eventsRes, seatsRes] = await Promise.all([
        eventService.getAllEvents(),
        eventService.getEventSeats(eventId),
      ]);
      const matchedEvent = (eventsRes.data || []).find((e) => e.id === eventId) || null;
      setEventInfo(matchedEvent);
      setSeats(seatsRes.data || []);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }, [eventId]);

  useEffect(() => {
    fetchSeatMap();
  }, [fetchSeatMap]);

  return { eventInfo, seats, loading, error, refetch: fetchSeatMap };
}
