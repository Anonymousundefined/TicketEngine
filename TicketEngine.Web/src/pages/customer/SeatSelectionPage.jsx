import { useState } from 'react';
import { useParams, Link, useNavigate } from 'react-router-dom';
import { ArrowLeft, RefreshCw, CheckCircle2, AlertCircle, RotateCcw, Calendar, MapPin } from 'lucide-react';
import { useEventSeatMap } from '../../hooks/useEvents';
import { bookingService } from '../../services/bookingService';
import { useAuth } from '../../context/AuthContext';

export function SeatSelectionPage() {
  const { eventId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();

  const { eventInfo, seats, loading, error: loadError, refetch } = useEventSeatMap(eventId);
  const [selectedSeat, setSelectedSeat] = useState(null);
  const [bookingLoading, setBookingLoading] = useState(false);
  const [actionError, setActionError] = useState('');
  const [lastBookingAttempt, setLastBookingAttempt] = useState(null);
  const [bookingBanner, setBookingBanner] = useState(null);

  const executeBooking = async (seatId, seatNumber, idempotencyKey) => {
    if (!user) {
      navigate('/login');
      return;
    }

    setBookingLoading(true);
    setActionError('');
    try {
      const res = await bookingService.bookSeat({ eventId, seatId, idempotencyKey });

      setLastBookingAttempt({ seatId, seatNumber, idempotencyKey });
      setBookingBanner({
        seatNumber,
        isReplay: res.idempotentReplay,
        bookingId: res.data?.bookingId || res.data?.id,
      });
      setSelectedSeat(null);
      await refetch();
    } catch (err) {
      setActionError(err.message);
      await refetch();
    } finally {
      setBookingLoading(false);
    }
  };

  const handleBookSelected = () => {
    if (!selectedSeat) return;
    executeBooking(selectedSeat.id, selectedSeat.seatNumber, crypto.randomUUID());
  };

  const handleSimulateRetry = () => {
    if (!lastBookingAttempt) return;
    executeBooking(
      lastBookingAttempt.seatId,
      lastBookingAttempt.seatNumber,
      lastBookingAttempt.idempotencyKey
    );
  };

  const displayError = actionError || loadError;

  return (
    <div className="min-h-[calc(100vh-4rem)] bg-slate-950 text-white py-6 sm:py-10 px-4 sm:px-6 pb-28 lg:pb-12">
      <div className="max-w-5xl mx-auto">
        <div className="flex items-center justify-between gap-2 mb-6">
          <Link
            to="/events"
            className="inline-flex items-center gap-2 text-sm text-slate-400 hover:text-white transition py-1"
          >
            <ArrowLeft className="w-4 h-4" />
            <span>All Events</span>
          </Link>

          <button
            onClick={refetch}
            disabled={loading}
            className="inline-flex items-center gap-1.5 text-xs bg-slate-900 hover:bg-slate-800 border border-slate-800 px-3 py-2 rounded-xl text-slate-300 transition cursor-pointer"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
            <span>Refresh</span>
          </button>
        </div>

        {eventInfo && (
          <div className="bg-slate-900/80 border border-slate-800 rounded-2xl p-5 sm:p-6 mb-6">
            <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">{eventInfo.name}</h1>
            <div className="flex flex-wrap items-center gap-4 text-slate-400 text-xs sm:text-sm mt-2">
              <span className="inline-flex items-center gap-1.5">
                <MapPin className="w-4 h-4 text-indigo-400" />
                {eventInfo.venue}
              </span>
              <span className="inline-flex items-center gap-1.5">
                <Calendar className="w-4 h-4 text-indigo-400" />
                {new Date(eventInfo.startsAtUtc).toLocaleString(undefined, {
                  weekday: 'short',
                  month: 'short',
                  day: 'numeric',
                  hour: '2-digit',
                  minute: '2-digit',
                })}
              </span>
            </div>
          </div>
        )}

        {displayError && (
          <div className="mb-6 flex items-start gap-2.5 bg-rose-500/10 border border-rose-500/30 text-rose-300 text-sm p-4 rounded-2xl">
            <AlertCircle className="w-5 h-5 shrink-0 mt-0.5" />
            <span>{displayError}</span>
          </div>
        )}

        {bookingBanner && (
          <div className="mb-6 bg-emerald-500/10 border border-emerald-500/30 rounded-2xl p-4 sm:p-5">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
              <div className="flex items-start gap-3">
                <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0 mt-0.5" />
                <div>
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-bold text-emerald-300">
                      Seat {bookingBanner.seatNumber} Reserved
                    </span>
                    {bookingBanner.isReplay && (
                      <span className="text-xs font-medium bg-amber-500/20 text-amber-200 border border-amber-500/30 px-2.5 py-0.5 rounded-full">
                        Duplicate Retry Protected
                      </span>
                    )}
                  </div>
                  <p className="text-xs text-slate-400 mt-1">
                    {bookingBanner.isReplay
                      ? 'Duplicate request safely intercepted—no double booking created.'
                      : 'Your ticket is now available in My Tickets.'}
                  </p>
                </div>
              </div>

              <div className="flex items-center gap-2">
                <button
                  onClick={handleSimulateRetry}
                  disabled={bookingLoading}
                  className="inline-flex items-center gap-1.5 bg-slate-900 hover:bg-slate-800 border border-slate-700 text-slate-200 text-xs font-medium px-3.5 py-2.5 rounded-xl transition cursor-pointer"
                >
                  <RotateCcw className="w-3.5 h-3.5" />
                  <span>Test Retry</span>
                </button>
                <Link
                  to="/my-bookings"
                  className="bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-semibold px-4 py-2.5 rounded-xl transition"
                >
                  View Ticket
                </Link>
              </div>
            </div>
          </div>
        )}

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Auditorium Seat Map */}
          <div className="lg:col-span-2 bg-slate-900/80 border border-slate-800 rounded-2xl p-5 sm:p-7">
            <div className="max-w-md mx-auto mb-8">
              <div className="h-2 rounded-full bg-gradient-to-r from-indigo-500/20 via-indigo-400 to-indigo-500/20 shadow-[0_6px_24px_rgba(99,102,241,0.45)]" />
              <p className="text-center text-[11px] font-medium uppercase tracking-[0.25em] text-slate-400 mt-2.5">
                Stage
              </p>
            </div>

            <div className="grid grid-cols-4 sm:grid-cols-6 md:grid-cols-8 gap-2.5">
              {seats.map((seat) => {
                const isBooked = seat.status !== 'Available';
                const isSelected = selectedSeat?.id === seat.id;

                return (
                  <button
                    key={seat.id}
                    type="button"
                    disabled={isBooked}
                    onClick={() => setSelectedSeat(isSelected ? null : seat)}
                    className={`min-h-[44px] py-2.5 rounded-xl text-xs font-semibold border transition-all ${
                      isBooked
                        ? 'bg-slate-950/80 border-slate-800/80 text-slate-600 cursor-not-allowed'
                        : isSelected
                        ? 'bg-indigo-600 border-indigo-400 text-white scale-105 shadow-lg shadow-indigo-600/30 cursor-pointer'
                        : 'bg-slate-950/60 border-emerald-500/30 text-emerald-300 hover:border-emerald-400 hover:bg-emerald-500/10 cursor-pointer'
                    }`}
                  >
                    {seat.seatNumber}
                  </button>
                );
              })}
            </div>

            <div className="flex flex-wrap items-center justify-center gap-6 mt-8 pt-5 border-t border-slate-800/80 text-xs text-slate-400">
              <span className="flex items-center gap-2">
                <span className="w-3.5 h-3.5 rounded-md bg-slate-950 border border-emerald-500/40" />
                Available
              </span>
              <span className="flex items-center gap-2">
                <span className="w-3.5 h-3.5 rounded-md bg-indigo-600" />
                Selected
              </span>
              <span className="flex items-center gap-2">
                <span className="w-3.5 h-3.5 rounded-md bg-slate-950 border border-slate-800" />
                Reserved
              </span>
            </div>
          </div>

          {/* Checkout Card */}
          <div className="bg-slate-900/80 border border-slate-800 rounded-2xl p-6 h-fit flex flex-col justify-between">
            <div>
              <h2 className="text-lg font-bold text-white">Your Selection</h2>
              <p className="text-xs text-slate-400 mt-1">
                {selectedSeat
                  ? 'Ready to confirm your reservation.'
                  : 'Tap an available seat on the map to continue.'}
              </p>

              <div className="mt-6 bg-slate-950/80 border border-slate-800/80 rounded-xl p-4 space-y-3 text-sm">
                <div className="flex items-center justify-between">
                  <span className="text-slate-400">Seat</span>
                  <span className="font-bold text-white text-base">
                    {selectedSeat ? selectedSeat.seatNumber : '—'}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-slate-400">Status</span>
                  <span className="text-xs font-medium text-emerald-400">
                    {selectedSeat ? 'Available' : 'Awaiting selection'}
                  </span>
                </div>
              </div>
            </div>

            <button
              type="button"
              disabled={!selectedSeat || bookingLoading}
              onClick={handleBookSelected}
              className="mt-6 w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-40 text-white font-semibold py-3.5 rounded-xl shadow-lg shadow-indigo-600/20 transition cursor-pointer text-sm"
            >
              {bookingLoading
                ? 'Confirming...'
                : !user
                ? 'Sign In to Reserve'
                : selectedSeat
                ? `Reserve Seat ${selectedSeat.seatNumber}`
                : 'Select a Seat'}
            </button>
          </div>
        </div>
      </div>

      {/* Sticky Bottom Action Bar on Mobile & Tablet */}
      {selectedSeat && (
        <div className="lg:hidden fixed bottom-0 inset-x-0 bg-slate-950/95 backdrop-blur-xl border-t border-slate-800 px-4 py-3.5 z-40">
          <div className="max-w-5xl mx-auto flex items-center justify-between gap-4">
            <div>
              <span className="block text-[11px] uppercase tracking-wider text-slate-400">Seat Selected</span>
              <span className="font-bold text-lg text-white">{selectedSeat.seatNumber}</span>
            </div>
            <button
              type="button"
              disabled={bookingLoading}
              onClick={handleBookSelected}
              className="bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold px-6 py-3 rounded-xl text-sm shadow-lg shadow-indigo-600/20 transition cursor-pointer"
            >
              {bookingLoading ? 'Confirming...' : !user ? 'Sign In' : `Reserve ${selectedSeat.seatNumber}`}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
