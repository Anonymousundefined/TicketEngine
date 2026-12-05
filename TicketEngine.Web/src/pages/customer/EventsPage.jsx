import { Link } from 'react-router-dom';
import { Calendar, MapPin, ArrowRight, Loader2, AlertCircle, Sparkles } from 'lucide-react';
import { useEvents } from '../../hooks/useEvents';

export function EventsPage() {
  const { events, loading, error } = useEvents();

  return (
    <div className="min-h-[calc(100vh-4rem)] bg-slate-950 text-white">
      {/* Subtle Ambient Hero */}
      <div className="relative overflow-hidden border-b border-slate-800/80 bg-gradient-to-b from-indigo-950/30 via-slate-950 to-slate-950">
        <div className="max-w-6xl mx-auto px-4 sm:px-6 py-10 sm:py-14">
          <div className="inline-flex items-center gap-2 text-xs font-medium text-indigo-300 bg-indigo-500/10 border border-indigo-500/20 px-3 py-1 rounded-full mb-4">
            <Sparkles className="w-3.5 h-3.5" />
            <span>Instant Seat Reservation</span>
          </div>
          <h1 className="text-3xl sm:text-4xl font-bold tracking-tight text-white">
            Upcoming Events
          </h1>
          <p className="text-slate-400 text-sm sm:text-base mt-2 max-w-xl">
            Browse live concerts, shows, and conferences. Pick your exact seat and get instant confirmation.
          </p>
        </div>
      </div>

      <div className="max-w-6xl mx-auto px-4 sm:px-6 py-8 sm:py-10">
        {loading && (
          <div className="flex items-center justify-center py-20 text-slate-400 gap-2.5 text-sm">
            <Loader2 className="w-5 h-5 animate-spin text-indigo-500" />
            <span>Loading events...</span>
          </div>
        )}

        {error && (
          <div className="flex items-center gap-2.5 bg-rose-500/10 border border-rose-500/30 text-rose-300 p-4 rounded-2xl text-sm">
            <AlertCircle className="w-5 h-5 shrink-0" />
            <span>{error}</span>
          </div>
        )}

        {!loading && !error && events.length === 0 && (
          <div className="bg-slate-900/60 border border-slate-800 rounded-2xl p-12 text-center">
            <p className="text-slate-200 font-semibold text-lg">No events scheduled yet</p>
            <p className="text-slate-400 text-sm mt-1">
              Check back soon for upcoming shows.
            </p>
          </div>
        )}

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {events.map((ev) => {
            const pctLeft = ev.totalSeats > 0 ? Math.round((ev.availableSeats / ev.totalSeats) * 100) : 0;
            const isSoldOut = ev.availableSeats === 0;

            return (
              <div
                key={ev.id}
                className="group bg-slate-900/70 hover:bg-slate-900 border border-slate-800 hover:border-indigo-500/40 rounded-2xl p-6 flex flex-col justify-between transition-all duration-200 shadow-lg shadow-black/20"
              >
                <div>
                  <div className="flex items-center justify-between gap-2 mb-4">
                    <span
                      className={`text-xs font-medium px-2.5 py-1 rounded-full border ${
                        isSoldOut
                          ? 'bg-rose-500/10 text-rose-300 border-rose-500/20'
                          : pctLeft <= 25
                          ? 'bg-amber-500/10 text-amber-300 border-amber-500/20'
                          : 'bg-emerald-500/10 text-emerald-300 border-emerald-500/20'
                      }`}
                    >
                      {isSoldOut ? 'Sold Out' : `${ev.availableSeats} seats available`}
                    </span>
                    <span className="text-xs text-slate-500">{ev.totalSeats} total</span>
                  </div>

                  <h2 className="text-xl font-bold text-white group-hover:text-indigo-200 transition">
                    {ev.name}
                  </h2>

                  <div className="mt-4 space-y-2.5 text-sm text-slate-400">
                    <div className="flex items-center gap-2.5">
                      <MapPin className="w-4 h-4 text-indigo-400 shrink-0" />
                      <span className="truncate">{ev.venue}</span>
                    </div>
                    <div className="flex items-center gap-2.5">
                      <Calendar className="w-4 h-4 text-indigo-400 shrink-0" />
                      <span>
                        {new Date(ev.startsAtUtc).toLocaleDateString(undefined, {
                          weekday: 'short',
                          month: 'short',
                          day: 'numeric',
                          hour: '2-digit',
                          minute: '2-digit',
                        })}
                      </span>
                    </div>
                  </div>

                  {/* Subtle Availability Bar */}
                  <div className="mt-5 w-full h-1.5 bg-slate-800 rounded-full overflow-hidden">
                    <div
                      className={`h-full rounded-full transition-all ${
                        isSoldOut ? 'bg-slate-700' : pctLeft <= 25 ? 'bg-amber-400' : 'bg-indigo-500'
                      }`}
                      style={{ width: `${pctLeft}%` }}
                    />
                  </div>
                </div>

                <Link
                  to={`/events/${ev.id}`}
                  className={`mt-6 w-full inline-flex items-center justify-center gap-2 font-semibold py-3 px-4 rounded-xl transition text-sm ${
                    isSoldOut
                      ? 'bg-slate-800 text-slate-400 hover:bg-slate-700'
                      : 'bg-indigo-600 hover:bg-indigo-500 text-white shadow-md shadow-indigo-600/20'
                  }`}
                >
                  <span>{isSoldOut ? 'View Seating' : 'Book Seats'}</span>
                  <ArrowRight className="w-4 h-4 group-hover:translate-x-0.5 transition-transform" />
                </Link>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}
