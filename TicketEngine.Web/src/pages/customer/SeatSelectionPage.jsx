import { useState, useEffect } from 'react';
import { useParams, Link, useNavigate } from 'react-router-dom';
import {
  ArrowLeft,
  RefreshCw,
  CheckCircle2,
  AlertCircle,
  RotateCcw,
  Calendar,
  MapPin,
  CreditCard,
  Smartphone,
  Building2,
  Clock,
  X,
} from 'lucide-react';
import { useEventSeatMap } from '../../hooks/useEvents';
import { bookingService } from '../../services/bookingService';
import { useAuth } from '../../context/AuthContext';

export function SeatSelectionPage() {
  const { eventId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();

  const { eventInfo, seats, loading, error: loadError, refetch } = useEventSeatMap(eventId);
  const [selectedSeat, setSelectedSeat] = useState(null);
  const [holdSession, setHoldSession] = useState(null); // { eventId, seatId, seatLabel, amount, expiresAtMs, idempotencyKey }
  const [remainingSeconds, setRemainingSeconds] = useState(0);
  const [paymentMethod, setPaymentMethod] = useState('UPI');
  const [upiId, setUpiId] = useState('');
  const [cardLast4, setCardLast4] = useState('4242');
  const [holdingSeat, setHoldingSeat] = useState(false);
  const [paying, setPaying] = useState(false);
  const [actionError, setActionError] = useState('');
  const [lastBookingAttempt, setLastBookingAttempt] = useState(null);
  const [bookingBanner, setBookingBanner] = useState(null);

  useEffect(() => {
    if (!holdSession) {
      setRemainingSeconds(0);
      return;
    }

    const updateTimer = () => {
      const secs = Math.max(0, Math.floor((holdSession.expiresAtMs - Date.now()) / 1000));
      setRemainingSeconds(secs);
      if (secs <= 0) {
        setHoldSession(null);
        setActionError('Seat hold expired after 5 minutes. Select the seat again to continue.');
        refetch();
      }
    };

    updateTimer();
    const interval = setInterval(updateTimer, 1000);
    return () => clearInterval(interval);
  }, [holdSession, refetch]);

  const formatCountdown = (totalSecs) => {
    const mins = Math.floor(totalSecs / 60);
    const secs = totalSecs % 60;
    return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
  };

  const handleStartCheckout = async () => {
    if (!selectedSeat) return;
    if (!user) {
      navigate('/login');
      return;
    }

    setHoldingSeat(true);
    setActionError('');
    try {
      const res = await bookingService.holdSeat({ eventId, seatId: selectedSeat.id });
      const data = res.data || {};
      const expiresAtMs = data.holdExpiresAtUtc
        ? new Date(data.holdExpiresAtUtc).getTime()
        : Date.now() + 5 * 60 * 1000;

      setHoldSession({
        eventId,
        seatId: selectedSeat.id,
        seatLabel: `${data.rowLabel || selectedSeat.rowLabel}${data.seatNumber ?? selectedSeat.seatNumber}`,
        amount: data.amount ?? selectedSeat.price ?? 0,
        expiresAtMs,
        idempotencyKey: crypto.randomUUID(),
      });
      await refetch();
    } catch (err) {
      setActionError(err.message);
      await refetch();
    } finally {
      setHoldingSeat(false);
    }
  };

  const handleCancelHold = async () => {
    if (!holdSession) return;
    try {
      await bookingService.releaseHold({ eventId: holdSession.eventId, seatId: holdSession.seatId });
    } catch {
      // Ignore release errors when closing modal
    } finally {
      setHoldSession(null);
      setSelectedSeat(null);
      await refetch();
    }
  };

  const executePaymentConfirmation = async (payload) => {
    setPaying(true);
    setActionError('');
    try {
      const res = await bookingService.confirmPayment(payload);
      const data = res.data || {};

      setLastBookingAttempt(payload);
      setBookingBanner({
        seatLabel: payload.seatLabel,
        amountPaid: data.amountPaid ?? payload.amount,
        paymentMethod: data.paymentMethod || payload.paymentMethod,
        paymentReference: data.paymentReference,
        isReplay: res.idempotentReplay,
      });
      setHoldSession(null);
      setSelectedSeat(null);
      await refetch();
    } catch (err) {
      setActionError(err.message);
      await refetch();
    } finally {
      setPaying(false);
    }
  };

  const handlePayAndBook = (e) => {
    e.preventDefault();
    if (!holdSession) return;

    const paymentReference =
      paymentMethod === 'UPI'
        ? `UPI-${(upiId.trim() || 'INSTANT').slice(0, 18)}`
        : paymentMethod === 'Card'
        ? `CARD-XXXX-${cardLast4 || '4242'}`
        : 'NETBANK-INSTANT';

    executePaymentConfirmation({
      eventId: holdSession.eventId,
      seatId: holdSession.seatId,
      seatLabel: holdSession.seatLabel,
      amount: holdSession.amount,
      paymentMethod,
      paymentReference,
      idempotencyKey: holdSession.idempotencyKey,
    });
  };

  const handleSimulateRetry = () => {
    if (!lastBookingAttempt) return;
    executePaymentConfirmation(lastBookingAttempt);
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

        {displayError && !holdSession && (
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
                      Seat {bookingBanner.seatLabel} Confirmed · ₹{Number(bookingBanner.amountPaid).toFixed(2)} Paid
                    </span>
                    {bookingBanner.isReplay && (
                      <span className="text-xs font-medium bg-amber-500/20 text-amber-200 border border-amber-500/30 px-2.5 py-0.5 rounded-full">
                        Duplicate Retry Protected
                      </span>
                    )}
                  </div>
                  <p className="text-xs text-slate-400 mt-1">
                    {bookingBanner.isReplay
                      ? 'Duplicate payment request safely intercepted—no double charge or booking.'
                      : `Paid via ${bookingBanner.paymentMethod}${
                          bookingBanner.paymentReference ? ` (${bookingBanner.paymentReference})` : ''
                        }. Your ticket is ready in My Tickets.`}
                  </p>
                </div>
              </div>

              <div className="flex items-center gap-2">
                <button
                  onClick={handleSimulateRetry}
                  disabled={paying}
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
                const isUnavailable = seat.status !== 'Available';
                const isSelected = selectedSeat?.id === seat.id;

                return (
                  <button
                    key={seat.id}
                    type="button"
                    disabled={isUnavailable}
                    onClick={() => setSelectedSeat(isSelected ? null : seat)}
                    className={`min-h-[44px] py-2.5 rounded-xl text-xs font-semibold border transition-all ${
                      isUnavailable
                        ? 'bg-slate-950/80 border-slate-800/80 text-slate-600 cursor-not-allowed'
                        : isSelected
                        ? 'bg-indigo-600 border-indigo-400 text-white scale-105 shadow-lg shadow-indigo-600/30 cursor-pointer'
                        : 'bg-slate-950/60 border-emerald-500/30 text-emerald-300 hover:border-emerald-400 hover:bg-emerald-500/10 cursor-pointer'
                    }`}
                  >
                    {seat.rowLabel}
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
                Held / Booked
              </span>
            </div>
          </div>

          {/* Checkout Summary Card */}
          <div className="bg-slate-900/80 border border-slate-800 rounded-2xl p-6 h-fit flex flex-col justify-between">
            <div>
              <h2 className="text-lg font-bold text-white">Your Selection</h2>
              <p className="text-xs text-slate-400 mt-1">
                {selectedSeat
                  ? 'Seat will be locked for 5 minutes during payment.'
                  : 'Tap an available seat on the map to continue.'}
              </p>

              <div className="mt-6 bg-slate-950/80 border border-slate-800/80 rounded-xl p-4 space-y-3 text-sm">
                <div className="flex items-center justify-between">
                  <span className="text-slate-400">Seat</span>
                  <span className="font-bold text-white text-base">
                    {selectedSeat ? `${selectedSeat.rowLabel}${selectedSeat.seatNumber}` : '—'}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-slate-400">Ticket Price</span>
                  <span className="font-semibold text-emerald-400">
                    {selectedSeat ? `₹${Number(selectedSeat.price).toFixed(2)}` : '—'}
                  </span>
                </div>
              </div>
            </div>

            <button
              type="button"
              disabled={!selectedSeat || holdingSeat}
              onClick={handleStartCheckout}
              className="mt-6 w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-40 text-white font-semibold py-3.5 rounded-xl shadow-lg shadow-indigo-600/20 transition cursor-pointer text-sm"
            >
              {holdingSeat
                ? 'Locking Seat...'
                : !user
                ? 'Sign In to Pay & Reserve'
                : selectedSeat
                ? `Proceed to Pay · ₹${Number(selectedSeat.price).toFixed(2)}`
                : 'Select a Seat'}
            </button>
          </div>
        </div>
      </div>

      {/* Sticky Bottom Action Bar on Mobile & Tablet */}
      {selectedSeat && !holdSession && (
        <div className="lg:hidden fixed bottom-0 inset-x-0 bg-slate-950/95 backdrop-blur-xl border-t border-slate-800 px-4 py-3.5 z-40">
          <div className="max-w-5xl mx-auto flex items-center justify-between gap-4">
            <div>
              <span className="block text-[11px] uppercase tracking-wider text-slate-400">
                Seat {selectedSeat.rowLabel}
                {selectedSeat.seatNumber}
              </span>
              <span className="font-bold text-lg text-white">₹{Number(selectedSeat.price).toFixed(2)}</span>
            </div>
            <button
              type="button"
              disabled={holdingSeat}
              onClick={handleStartCheckout}
              className="bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold px-6 py-3 rounded-xl text-sm shadow-lg shadow-indigo-600/20 transition cursor-pointer"
            >
              {holdingSeat ? 'Locking...' : !user ? 'Sign In' : 'Pay & Reserve'}
            </button>
          </div>
        </div>
      )}

      {/* Two-Phase Payment Checkout Modal */}
      {holdSession && (
        <div className="fixed inset-0 z-50 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="w-full max-w-md bg-slate-900 border border-slate-800 rounded-2xl p-6 shadow-2xl">
            <div className="flex items-center justify-between pb-4 border-b border-slate-800">
              <div>
                <h2 className="text-lg font-bold text-white">Complete Seat Payment</h2>
                <p className="text-xs text-slate-400 mt-0.5">
                  Seat <span className="text-white font-semibold">{holdSession.seatLabel}</span> ·{' '}
                  <span className="text-emerald-400 font-semibold">₹{Number(holdSession.amount).toFixed(2)}</span>
                </p>
              </div>
              <button
                type="button"
                onClick={handleCancelHold}
                disabled={paying}
                className="p-2 text-slate-400 hover:text-white rounded-lg hover:bg-slate-800 transition cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>

            <div className="mt-4 flex items-center justify-between bg-amber-500/10 border border-amber-500/30 text-amber-200 text-xs px-3.5 py-2.5 rounded-xl">
              <span className="inline-flex items-center gap-1.5">
                <Clock className="w-4 h-4 shrink-0" />
                Seat hold expires in
              </span>
              <span className="font-mono font-bold text-sm">{formatCountdown(remainingSeconds)}</span>
            </div>

            {actionError && (
              <div className="mt-4 flex items-start gap-2 bg-rose-500/10 border border-rose-500/30 text-rose-300 text-xs p-3 rounded-xl">
                <AlertCircle className="w-4 h-4 shrink-0 mt-0.5" />
                <span>{actionError}</span>
              </div>
            )}

            <form onSubmit={handlePayAndBook} className="mt-4 space-y-4">
              <div>
                <label className="block text-xs font-medium text-slate-400 mb-2">Select Payment Method</label>
                <div className="grid grid-cols-3 gap-2">
                  {[
                    { id: 'UPI', label: 'UPI', Icon: Smartphone },
                    { id: 'Card', label: 'Card', Icon: CreditCard },
                    { id: 'NetBanking', label: 'NetBanking', Icon: Building2 },
                  ].map(({ id, label, Icon }) => (
                    <button
                      key={id}
                      type="button"
                      onClick={() => setPaymentMethod(id)}
                      className={`flex flex-col items-center gap-1.5 py-3 px-2 rounded-xl border text-xs font-semibold transition cursor-pointer ${
                        paymentMethod === id
                          ? 'bg-indigo-600/20 border-indigo-500 text-indigo-300'
                          : 'bg-slate-950 border-slate-800 text-slate-400 hover:text-white'
                      }`}
                    >
                      <Icon className="w-4 h-4" />
                      <span>{label}</span>
                    </button>
                  ))}
                </div>
              </div>

              {paymentMethod === 'UPI' && (
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">UPI ID</label>
                  <input
                    type="text"
                    value={upiId}
                    onChange={(e) => setUpiId(e.target.value)}
                    placeholder="anmol@okaxis"
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-sm text-white focus:outline-none focus:border-indigo-500"
                  />
                </div>
              )}

              {paymentMethod === 'Card' && (
                <div>
                  <label className="block text-xs font-medium text-slate-400 mb-1.5">Last 4 Digits</label>
                  <input
                    type="text"
                    maxLength={4}
                    value={cardLast4}
                    onChange={(e) => setCardLast4(e.target.value.replace(/\D/g, ''))}
                    placeholder="4242"
                    className="w-full bg-slate-950 border border-slate-800 rounded-xl px-3.5 py-2.5 text-sm font-mono text-white focus:outline-none focus:border-indigo-500"
                  />
                </div>
              )}

              <div className="flex gap-2.5 pt-2">
                <button
                  type="button"
                  onClick={handleCancelHold}
                  disabled={paying}
                  className="px-4 py-3 bg-slate-800 hover:bg-slate-700 text-slate-300 text-sm font-medium rounded-xl transition cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={paying}
                  className="flex-1 bg-emerald-600 hover:bg-emerald-500 disabled:opacity-50 text-white font-semibold py-3 rounded-xl shadow-lg shadow-emerald-600/20 transition cursor-pointer text-sm"
                >
                  {paying ? 'Processing Payment...' : `Pay ₹${Number(holdSession.amount).toFixed(2)} & Confirm`}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
