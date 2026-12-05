import { useEffect, useState } from 'react';
import { PlusCircle, Loader2, CheckCircle2, AlertCircle, Phone, Mail, Clock } from 'lucide-react';
import { eventService } from '../../services/eventService';

export function AdminDashboardPage() {
  const [events, setEvents] = useState([]);
  const [selectedEventId, setSelectedEventId] = useState('');
  const [manifest, setManifest] = useState([]);
  const [loadingEvents, setLoadingEvents] = useState(true);
  const [loadingManifest, setLoadingManifest] = useState(false);

  const [title, setTitle] = useState('');
  const [venue, setVenue] = useState('');
  const [startsAt, setStartsAt] = useState('');
  const [rows, setRows] = useState(4);
  const [seatsPerRow, setSeatsPerRow] = useState(6);
  const [basePrice, setBasePrice] = useState(500);
  const [creating, setCreating] = useState(false);
  const [statusMsg, setStatusMsg] = useState({ type: '', text: '' });

  const loadEvents = async () => {
    setLoadingEvents(true);
    try {
      const res = await eventService.getAllEvents();
      const list = res.data || [];
      setEvents(list);
      if (list.length > 0 && !selectedEventId) {
        setSelectedEventId(list[0].id);
      }
    } catch (err) {
      setStatusMsg({ type: 'error', text: err.message });
    } finally {
      setLoadingEvents(false);
    }
  };

  useEffect(() => {
    loadEvents();
  }, []);

  useEffect(() => {
    if (!selectedEventId) return;
    setLoadingManifest(true);
    eventService
      .getEventBookingsManifest(selectedEventId)
      .then((res) => setManifest(res.data || []))
      .catch((err) => setStatusMsg({ type: 'error', text: err.message }))
      .finally(() => setLoadingManifest(false));
  }, [selectedEventId]);

  const handleCreateEvent = async (e) => {
    e.preventDefault();
    setStatusMsg({ type: '', text: '' });
    setCreating(true);
    try {
      const res = await eventService.createEvent({
        title,
        venue,
        startsAtUtc: new Date(startsAt).toISOString(),
        rows,
        seatsPerRow,
        basePrice,
      });
      setStatusMsg({
        type: 'success',
        text: `Published "${res.data.title}" (${res.data.totalSeats} seats).`,
      });
      setTitle('');
      setVenue('');
      setStartsAt('');
      await loadEvents();
      setSelectedEventId(res.data.id);
    } catch (err) {
      setStatusMsg({ type: 'error', text: err.message });
    } finally {
      setCreating(false);
    }
  };

  return (
    <div className="min-h-[calc(100vh-4rem)] bg-slate-950 text-white py-8 sm:py-10 px-4 sm:px-6">
      <div className="max-w-6xl mx-auto space-y-6 sm:space-y-8">
        <div className="border-b border-slate-800/80 pb-5">
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">Event Management</h1>
          <p className="text-slate-400 text-sm mt-1">
            Create events and view attendee bookings
          </p>
        </div>

        {statusMsg.text && (
          <div
            className={`flex items-center gap-2.5 p-4 rounded-2xl text-sm border ${
              statusMsg.type === 'success'
                ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
                : 'bg-rose-500/10 border-rose-500/30 text-rose-300'
            }`}
          >
            {statusMsg.type === 'success' ? (
              <CheckCircle2 className="w-5 h-5 shrink-0" />
            ) : (
              <AlertCircle className="w-5 h-5 shrink-0" />
            )}
            <span>{statusMsg.text}</span>
          </div>
        )}

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 sm:gap-8">
          <div className="bg-slate-900/80 border border-slate-800 rounded-2xl p-6 h-fit">
            <div className="flex items-center gap-2 text-amber-400 font-bold text-lg mb-5">
              <PlusCircle className="w-5 h-5" />
              <h2>New Event</h2>
            </div>

            <form onSubmit={handleCreateEvent} className="space-y-4">
              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  Event Title
                </label>
                <input
                  type="text"
                  required
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                  placeholder="Coldplay World Tour"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                />
              </div>

              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  Venue
                </label>
                <input
                  type="text"
                  required
                  value={venue}
                  onChange={(e) => setVenue(e.target.value)}
                  placeholder="DY Patil Stadium, Mumbai"
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                />
              </div>

              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  Date & Time
                </label>
                <input
                  type="datetime-local"
                  required
                  value={startsAt}
                  onChange={(e) => setStartsAt(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Rows
                  </label>
                  <input
                    type="number"
                    required
                    min={1}
                    max={26}
                    value={rows}
                    onChange={(e) => setRows(e.target.value)}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                  />
                </div>
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">
                    Seats / Row
                  </label>
                  <input
                    type="number"
                    required
                    min={1}
                    max={50}
                    value={seatsPerRow}
                    onChange={(e) => setSeatsPerRow(e.target.value)}
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-medium text-slate-400 mb-1.5">
                  Base Ticket Price (₹)
                </label>
                <input
                  type="number"
                  required
                  min={1}
                  step="0.01"
                  value={basePrice}
                  onChange={(e) => setBasePrice(e.target.value)}
                  className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
                />
              </div>

              <button
                type="submit"
                disabled={creating}
                className="w-full bg-amber-500 hover:bg-amber-400 disabled:opacity-50 text-slate-950 font-bold py-3 rounded-xl transition cursor-pointer text-sm"
              >
                {creating ? 'Publishing...' : 'Publish Event'}
              </button>
            </form>
          </div>

          <div className="lg:col-span-2 bg-slate-900/80 border border-slate-800 rounded-2xl p-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pb-5 border-b border-slate-800/80">
              <div>
                <h2 className="text-lg font-bold">Attendee List</h2>
                <p className="text-xs text-slate-400 mt-0.5">
                  {manifest.length} {manifest.length === 1 ? 'ticket' : 'tickets'} reserved
                </p>
              </div>

              <select
                value={selectedEventId}
                onChange={(e) => setSelectedEventId(e.target.value)}
                disabled={loadingEvents || events.length === 0}
                className="w-full sm:w-auto bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-base sm:text-sm text-white focus:outline-none focus:border-amber-500"
              >
                {events.map((ev) => (
                  <option key={ev.id} value={ev.id}>
                    {ev.title} ({ev.totalSeats - ev.availableSeats}/{ev.totalSeats})
                  </option>
                ))}
              </select>
            </div>

            {loadingManifest ? (
              <div className="flex items-center justify-center py-16 text-slate-400 gap-2 text-sm">
                <Loader2 className="w-5 h-5 animate-spin text-amber-400" />
                <span>Loading attendees...</span>
              </div>
            ) : manifest.length === 0 ? (
              <div className="py-16 text-center text-slate-500 text-sm">
                No tickets booked for this event yet.
              </div>
            ) : (
              <>
                <div className="md:hidden mt-4 space-y-3">
                  {manifest.map((row) => (
                    <div
                      key={row.bookingId}
                      className="bg-slate-950/80 border border-slate-800 rounded-xl p-4 space-y-2"
                    >
                      <div className="flex items-center justify-between">
                        <span className="font-semibold text-white">{row.customerName}</span>
                        <span className="font-bold text-xs bg-amber-500/15 text-amber-400 border border-amber-500/30 px-2.5 py-0.5 rounded-md">
                          Seat {row.seatNumber}
                        </span>
                      </div>
                      <div className="text-xs text-slate-400 space-y-1">
                        <div className="flex items-center gap-1.5">
                          <Mail className="w-3.5 h-3.5 text-slate-500" />
                          <span>{row.customerEmail}</span>
                        </div>
                        <div className="flex items-center gap-1.5">
                          <Phone className="w-3.5 h-3.5 text-slate-500" />
                          <span>{row.customerPhone}</span>
                        </div>
                        <div className="flex items-center gap-1.5">
                          <Clock className="w-3.5 h-3.5 text-slate-500" />
                          <span>{new Date(row.bookedAtUtc).toLocaleString()}</span>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>

                <div className="hidden md:block mt-4 overflow-x-auto">
                  <table className="w-full text-left text-sm">
                    <thead>
                      <tr className="border-b border-slate-800 text-xs uppercase text-slate-400">
                        <th className="py-3 px-2">Seat</th>
                        <th className="py-3 px-2">Attendee</th>
                        <th className="py-3 px-2">Mobile</th>
                        <th className="py-3 px-2">Reserved</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-800/70">
                      {manifest.map((row) => (
                        <tr key={row.bookingId} className="hover:bg-slate-950/50">
                          <td className="py-3 px-2 font-bold text-amber-400">
                            {row.seatNumber}
                          </td>
                          <td className="py-3 px-2">
                            <div className="font-medium text-white">{row.customerName}</div>
                            <div className="text-xs text-slate-400">{row.customerEmail}</div>
                          </td>
                          <td className="py-3 px-2 text-xs text-slate-300">
                            {row.customerPhone}
                          </td>
                          <td className="py-3 px-2 text-xs text-slate-400">
                            {new Date(row.bookedAtUtc).toLocaleString()}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
