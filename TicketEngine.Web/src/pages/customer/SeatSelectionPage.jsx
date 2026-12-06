import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useState, useEffect, useMemo, useRef } from 'react';
import { useParams, Link, useNavigate } from 'react-router-dom';
import {
  ArrowLeft,
  RefreshCw,
  CheckCircle2,
  AlertCircle,
  RotateCcw,
  Calendar,
  MapPin,
  ShieldCheck,
} from 'lucide-react';
import { useEventSeatMap } from '../../hooks/useEvents';
import { bookingService } from '../../services/bookingService';
import { httpRequest } from '../../api/httpClient';
import { useAuth } from '../../context/AuthContext';

function loadRazorpayScript() {
  return new Promise((resolve) => {
    if (window.Razorpay) {
      resolve(true);
      return;
    }
    const script = document.createElement('script');
    script.src = 'https://checkout.razorpay.com/v1/checkout.js';
    script.onload = () => resolve(true);
    script.onerror = () => resolve(false);
    document.body.appendChild(script);
  });
}

export function SeatSelectionPage() {
  const { eventId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();

  const { eventInfo, seats, loading, error: loadError, refetch } = useEventSeatMap(eventId);
  const [selectedSeats, setSelectedSeats] = useState([]);
  const [processing, setProcessing] = useState(false);
  const [actionError, setActionError] = useState('');
  const [refundNotice, setRefundNotice] = useState(null);
  const [lastBookingAttempt, setLastBookingAttempt] = useState(null);
  const [bookingBanner, setBookingBanner] = useState(null);

  const [presenceCounts, setPresenceCounts] = useState({});
  const prevSeatIdsRef = useRef([]);
  const sessionId = useMemo(() => {
    let id = sessionStorage.getItem("te_seat_session_id");
    if (!id) {
      id = crypto.randomUUID ? crypto.randomUUID() : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
      sessionStorage.setItem("te_seat_session_id", id);
    }
    return id;
  }, []);

  const selectedSeatIds = useMemo(
    () => selectedSeats.map((s) => s.id),
    [selectedSeats]
  );

  const totalSelectedPrice = useMemo(
    () => selectedSeats.reduce((sum, s) => sum + Number(s.price || 0), 0),
    [selectedSeats]
  );

  const selectedLabelsText = useMemo(
    () => selectedSeats.map((s) => `${s.rowLabel}${s.seatNumber}`).join(', '),
    [selectedSeats]
  );

  useEffect(() => {
    if (!eventId) return;
    let active = true;
    const currentIds = selectedSeatIds;
    const previousIds = prevSeatIdsRef.current;
    const removedIds = previousIds.filter((id) => !currentIds.includes(id));
    prevSeatIdsRef.current = currentIds;

    const sendHeartbeatAndPoll = async (idsToClear = []) => {
      try {
        if (idsToClear.length > 0) {
          await Promise.all(
            idsToClear.map((removedId) =>
              httpRequest("/api/seat-presence/heartbeat", {
                method: "POST",
                body: {
                  eventId,
                  seatId: null,
                  previousSeatId: removedId,
                  sessionId,
                },
                skipAuthRedirect: true,
              })
            )
          );
        }

        const primarySeatId = currentIds[0] || null;
        const res = await httpRequest("/api/seat-presence/heartbeat", {
          method: "POST",
          body: {
            eventId,
            seatId: primarySeatId,
            seatIds: currentIds,
            previousSeatId: null,
            sessionId,
          },
          skipAuthRedirect: true,
        });
        if (active && res?.data?.counts) {
          setPresenceCounts(res.data.counts);
        }
      } catch {
        // Ignore transient presence network errors
      }
    };

    sendHeartbeatAndPoll(removedIds);
    const interval = window.setInterval(() => sendHeartbeatAndPoll([]), 2000);

    return () => {
      active = false;
      window.clearInterval(interval);
    };
  }, [eventId, selectedSeatIds, sessionId]);

  useEffect(() => {
    if (!eventId || !sessionId) return;
    const baseUrl = import.meta.env.VITE_API_BASE_URL || 'https://ticketengine.onrender.com';

    const clearCurrentSeat = (useKeepalive = false) => {
      const activeSeatIds = prevSeatIdsRef.current;
      if (!activeSeatIds || activeSeatIds.length === 0) return;
      prevSeatIdsRef.current = [];

      activeSeatIds.forEach((activeSeatId) => {
        const payload = JSON.stringify({
          eventId,
          seatId: null,
          previousSeatId: activeSeatId,
          sessionId,
        });

        if (useKeepalive && typeof fetch === 'function') {
          fetch(`${baseUrl}/api/seat-presence/heartbeat`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: payload,
            keepalive: true,
          }).catch(() => {});
        } else {
          httpRequest('/api/seat-presence/heartbeat', {
            method: 'POST',
            body: {
              eventId,
              seatId: null,
              previousSeatId: activeSeatId,
              sessionId,
            },
            skipAuthRedirect: true,
          }).catch(() => {});
        }
      });
    };

    const onPageHide = () => clearCurrentSeat(true);
    window.addEventListener('pagehide', onPageHide);

    return () => {
      window.removeEventListener('pagehide', onPageHide);
      clearCurrentSeat(false);
    };
  }, [eventId, sessionId]);

  useEffect(() => {
    if (!eventId) return;
    const baseUrl = import.meta.env.VITE_API_BASE_URL || 'https://ticketengine.onrender.com';
    const connection = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/seats`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('SeatsBooked', ({ seatIds }) => {
      if (!Array.isArray(seatIds) || seatIds.length === 0) return;
      const bookedSet = new Set(seatIds.map(String));
      setSelectedSeats((prev) => prev.filter((s) => !bookedSet.has(String(s.id))));
      refetch();
    });

    let disposed = false;
    connection
      .start()
      .then(() => {
        if (!disposed) return connection.invoke('JoinEvent', String(eventId));
      })
      .catch(() => {});

    return () => {
      disposed = true;
      connection.stop().catch(() => {});
    };
  }, [eventId, refetch]);





  const verifyAndFinalize = async (payload) => {
    setProcessing(true);
    setActionError('');
    setRefundNotice(null);
    try {
      const res = await bookingService.verifyRazorpayPayment(payload);
      const data = res.data || {};

      setLastBookingAttempt(payload);
      setBookingBanner({
        seatLabel: payload.seatLabel,
        amountPaid: data.amountPaid ?? payload.amountInRupees,
        paymentReference: data.paymentReference || payload.razorpayPaymentId,
        isReplay: res.idempotentReplay,
      });
      setSelectedSeats([]);
      await refetch();
    } catch (err) {
      if (err?.status === 409 && err?.data?.refundQueued) {
        setSelectedSeats([]);
        setRefundNotice({
          paymentId: err.data.paymentId || '',
          message: err.message || 'Seat conflict occurred. Automatic refund has been initiated.',
        });
      } else {
        setActionError(err.message);
      }
      await refetch();
    } finally {
      setProcessing(false);
    }
  };

  const handlePayWithRazorpay = async () => {
    if (selectedSeats.length === 0) return;
    if (!user) {
      navigate('/login');
      return;
    }

    setProcessing(true);
    setActionError('');
    setRefundNotice(null);

    try {
      const sdkLoaded = await loadRazorpayScript();
      if (!sdkLoaded) {
        throw new Error('Failed to load Razorpay Checkout SDK. Check your internet connection.');
      }

      const seatIdsSnapshot = [...selectedSeatIds];
      const seatLabelSnapshot = selectedLabelsText;

      // 1. Lock seats for 5 minutes and create Razorpay Order on backend
      const orderRes = await bookingService.createRazorpayOrder({
        eventId,
        seatIds: seatIdsSnapshot,
      });
      const order = orderRes.data;
      const idempotencyKey = crypto.randomUUID();
      await refetch();

      // 2. Open official Razorpay Checkout modal
      const options = {
        key: order.keyId,
        amount: order.amountInPaise,
        currency: order.currency || 'INR',
        name: 'TicketEngine',
        description: `${eventInfo?.name || 'Event'} · Seats ${order.seatLabel || seatLabelSnapshot}`,
        order_id: order.orderId,
        prefill: {
          name: user.fullName || '',
          email: user.email || '',
          contact: user.phoneNumber || '',
        },
        theme: {
          color: '#4f46e5',
        },
        handler: async (response) => {
          await verifyAndFinalize({
            eventId,
            seatIds: order.seatIds || seatIdsSnapshot,
            seatLabel: order.seatLabel || seatLabelSnapshot,
            amountInRupees: order.amountInPaise / 100,
            razorpayOrderId: response.razorpay_order_id,
            razorpayPaymentId: response.razorpay_payment_id,
            razorpaySignature: response.razorpay_signature,
            idempotencyKey,
          });
        },
        modal: {
          ondismiss: async () => {
            try {
              await bookingService.releaseHold({ eventId, seatIds: seatIdsSnapshot });
            } catch {
              // Ignore release errors
            } finally {
              setProcessing(false);
              await refetch();
            }
          },
        },
      };

      const rzp = new window.Razorpay(options);
      rzp.on('payment.failed', async (failure) => {
        setActionError(failure?.error?.description || 'Payment failed or was declined.');
        try {
          await bookingService.releaseHold({ eventId, seatIds: seatIdsSnapshot });
        } catch {
          // Ignore release errors
        } finally {
          setProcessing(false);
          await refetch();
        }
      });

      rzp.open();
    } catch (err) {
      const rawMsg = err?.message || 'Unable to verify payment for this seat.';
      const isConflict =
        err?.status === 409 ||
        /conflict|already booked|not available|taken|held by another|sold out/i.test(rawMsg);

      if (isConflict && err?.status === 409 && err?.data?.refundQueued) {
        const seatDesc = selectedLabelsText ? `Seats ${selectedLabelsText}` : 'Selected seats';
        setSelectedSeats([]);
        setRefundNotice({
          paymentId: err.data.paymentId || '',
          message:
            err.message ||
            `${seatDesc} could not be confirmed due to a seat conflict. Automatic refund has been initiated.`,
        });
      } else if (isConflict) {
        const seatDesc = selectedLabelsText ? `Seats ${selectedLabelsText}` : 'Selected seats';
        setSelectedSeats([]);
        setActionError(
          `${seatDesc} could not be confirmed due to a seat conflict. Select available seats on the map, or check My Tickets (/my-bookings) and your payment/refund status if an amount was debited.`
        );
      } else {
        setActionError(rawMsg);
      }
      setProcessing(false);
      await refetch();
    }
  };

  const handleSimulateRetry = () => {
    if (!lastBookingAttempt) return;
    verifyAndFinalize(lastBookingAttempt);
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

        {refundNotice && (
          <div className="mb-6 bg-amber-500/10 border border-amber-500/40 text-amber-200 text-sm p-4 rounded-2xl">
            <div className="flex items-start gap-2.5">
              <AlertCircle className="w-5 h-5 shrink-0 mt-0.5 text-amber-400" />
              <div>
                <p className="font-semibold text-amber-100">Automatic Refund Queued</p>
                <p className="mt-1 text-amber-200/90">{refundNotice.message}</p>
                {refundNotice.paymentId && (
                  <p className="mt-1.5 text-xs font-mono text-amber-300">
                    Payment Reference: {refundNotice.paymentId}
                  </p>
                )}
              </div>
            </div>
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
                      ? 'Duplicate payment verification safely intercepted—no double booking created.'
                      : `Verified via Razorpay (${bookingBanner.paymentReference}). Your ticket is ready in My Tickets.`}
                  </p>
                </div>
              </div>

              <div className="flex items-center gap-2">
                <button
                  onClick={handleSimulateRetry}
                  disabled={processing}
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
                const isSelected = selectedSeats.some((s) => s.id === seat.id);

                const viewerCount = presenceCounts[seat.id] || 0;
                const showCounter = !isUnavailable && viewerCount >= 2;

                return (
                  <button
                    key={seat.id}
                    type="button"
                    disabled={isUnavailable}
                    onClick={() =>
    setSelectedSeats((prev) =>
      prev.some((s) => s.id === seat.id)
        ? prev.filter((s) => s.id !== seat.id)
        : [...prev, seat]
    )
  }
                    title={showCounter ? `${viewerCount} people viewing this seat` : undefined}
                    className={`relative min-h-[44px] py-2.5 rounded-xl text-xs font-semibold border transition-all ${
                      isUnavailable
                        ? 'bg-slate-950/80 border-slate-800/80 text-slate-600 cursor-not-allowed'
                        : isSelected
                        ? 'bg-indigo-600 border-indigo-400 text-white scale-105 shadow-lg shadow-indigo-600/30 cursor-pointer'
                        : 'bg-slate-950/60 border-emerald-500/30 text-emerald-300 hover:border-emerald-400 hover:bg-emerald-500/10 cursor-pointer'
                    }`}
                  >
                    {showCounter && (
                      <span className="absolute -top-1.5 -right-1.5 min-w-[18px] h-[18px] px-1 rounded-full bg-amber-400 text-slate-950 text-[10px] font-extrabold flex items-center justify-center shadow">
                        {viewerCount}
                      </span>
                    )}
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

          {/* Checkout Card */}
          <div className="bg-slate-900/80 border border-slate-800 rounded-2xl p-6 h-fit flex flex-col justify-between">
            <div>
              <h2 className="text-lg font-bold text-white">Your Selection</h2>
              <p className="text-xs text-slate-400 mt-1">
                {selectedSeats.length > 0
                  ? `${selectedSeats.length} seat${selectedSeats.length > 1 ? 's' : ''} lock for 5 minutes while you pay securely via Razorpay.`
                  : 'Tap one or more available seats on the map to continue.'}
              </p>

              <div className="mt-6 bg-slate-950/80 border border-slate-800/80 rounded-xl p-4 space-y-3 text-sm">
                <div className="flex items-center justify-between gap-3">
                  <span className="text-slate-400">Seats ({selectedSeats.length})</span>
                  <span className="font-bold text-white text-sm text-right">
                    {selectedSeats.length > 0 ? selectedLabelsText : '—'}
                  </span>
                </div>
                <div className="flex items-center justify-between">
                  <span className="text-slate-400">Total Payable</span>
                  <span className="font-semibold text-emerald-400">
                    {selectedSeats.length > 0 ? `₹${totalSelectedPrice.toFixed(2)}` : '—'}
                  </span>
                </div>
              </div>
            </div>

            <button
              type="button"
              disabled={selectedSeats.length === 0 || processing}
              onClick={handlePayWithRazorpay}
              className="mt-6 w-full bg-indigo-600 hover:bg-indigo-500 disabled:opacity-40 text-white font-semibold py-3.5 rounded-xl shadow-lg shadow-indigo-600/20 transition cursor-pointer text-sm"
            >
              {processing
                ? 'Opening Razorpay...'
                : !user
                ? 'Sign In to Pay & Reserve'
                : selectedSeats.length > 0
                ? `Pay ₹${totalSelectedPrice.toFixed(2)} (${selectedSeats.length} seat${selectedSeats.length > 1 ? 's' : ''})`
                : 'Select Seats'}
            </button>

            <div className="mt-3 flex items-center justify-center gap-1.5 text-[11px] text-slate-500">
              <ShieldCheck className="w-3.5 h-3.5 text-emerald-400" />
              <span>UPI, Cards &amp; NetBanking secured by Razorpay</span>
            </div>
          </div>
        </div>
      </div>

      {/* Sticky Bottom Action Bar on Mobile & Tablet */}
      {selectedSeats.length > 0 && (
        <div className="lg:hidden fixed bottom-0 inset-x-0 bg-slate-950/95 backdrop-blur-xl border-t border-slate-800 px-4 py-3.5 z-40">
          <div className="max-w-5xl mx-auto flex items-center justify-between gap-4">
            <div>
              <span className="block text-[11px] uppercase tracking-wider text-slate-400">
                {selectedSeats.length} Seat{selectedSeats.length > 1 ? 's' : ''}: {selectedLabelsText}
              </span>
              <span className="font-bold text-lg text-white">₹{totalSelectedPrice.toFixed(2)}</span>
            </div>
            <button
              type="button"
              disabled={processing}
              onClick={handlePayWithRazorpay}
              className="bg-indigo-600 hover:bg-indigo-500 disabled:opacity-50 text-white font-semibold px-6 py-3 rounded-xl text-sm shadow-lg shadow-indigo-600/20 transition cursor-pointer"
            >
              {processing ? 'Opening...' : !user ? 'Sign In' : 'Pay via Razorpay'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
