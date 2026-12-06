import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Ticket, Calendar, MapPin, Loader2, CheckCircle2, Download } from 'lucide-react';
import { useMyBookings } from '../../hooks/useBookings';
import { bookingService } from '../../services/bookingService';
import { BookingListShimmer } from '../../components/ShimmerSkeleton';

export function MyBookingsPage() {
  const { bookings, loading, error } = useMyBookings();
  const [downloadingId, setDownloadingId] = useState(null);
  const [downloadError, setDownloadError] = useState('');

  const handleDownloadPdf = async (bookingId) => {
    setDownloadError('');
    setDownloadingId(bookingId);
    let url = null;
    try {
      const blob = await bookingService.downloadBookingPdf(bookingId);
      url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `TicketEngine-Pass-${bookingId.replaceAll('-', '')}.pdf`;
      document.body.appendChild(link);
      link.click();
      link.remove();
    } catch (err) {
      setDownloadError(err?.message || 'Unable to download PDF ticket.');
    } finally {
      if (url) {
        window.URL.revokeObjectURL(url);
      }
      setDownloadingId(null);
    }
  };

  return (
    <div className="min-h-[calc(100vh-4rem)] bg-slate-950 text-white py-8 sm:py-12 px-4 sm:px-6">
      <div className="max-w-4xl mx-auto">
        <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">My Tickets</h1>
        <p className="text-slate-400 text-sm mt-1">
          Your confirmed event passes
        </p>

        {loading && (
          <div className="mt-6">
            <BookingListShimmer count={3} />
          </div>
        )}

        {error && (
          <div className="mt-6 bg-rose-500/10 border border-rose-500/30 text-rose-300 p-4 rounded-2xl text-sm">
            {error}
          </div>
        )}

        {downloadError && (
          <div className="mt-6 bg-rose-500/10 border border-rose-500/30 text-rose-300 p-4 rounded-2xl text-sm">
            {downloadError}
          </div>
        )}

        {!loading && !error && bookings.length === 0 && (
          <div className="mt-8 bg-slate-900/70 border border-slate-800 rounded-2xl p-12 text-center">
            <p className="text-slate-200 font-semibold text-lg">No tickets yet</p>
            <p className="text-slate-400 text-sm mt-1">
              Explore upcoming events and reserve your seat.
            </p>
            <Link
              to="/events"
              className="inline-block mt-5 bg-indigo-600 hover:bg-indigo-500 text-white text-sm font-semibold px-6 py-3 rounded-xl transition"
            >
              Browse Events
            </Link>
          </div>
        )}

        <div className="mt-8 space-y-4">
          {bookings.map((b) => {
            const isDownloading = downloadingId === b.bookingId;
            return (
              <div
                key={b.bookingId}
                className="bg-slate-900/80 border border-slate-800 rounded-2xl overflow-hidden flex flex-col sm:flex-row justify-between shadow-lg shadow-black/20"
              >
                {/* Main Ticket Body */}
                <div className="p-5 sm:p-6 space-y-2.5 flex-1">
                  <div className="flex items-center gap-2 text-xs font-medium text-emerald-400">
                    <CheckCircle2 className="w-3.5 h-3.5" />
                    <span>Confirmed Pass</span>
                  </div>

                  <h2 className="text-xl font-bold text-white">{b.eventName}</h2>

                  <div className="flex flex-wrap gap-4 text-xs sm:text-sm text-slate-400 pt-1">
                    <span className="inline-flex items-center gap-1.5">
                      <MapPin className="w-4 h-4 text-indigo-400" />
                      {b.venue}
                    </span>
                    <span className="inline-flex items-center gap-1.5">
                      <Calendar className="w-4 h-4 text-indigo-400" />
                      {new Date(b.startsAtUtc).toLocaleString(undefined, {
                        weekday: 'short',
                        month: 'short',
                        day: 'numeric',
                        hour: '2-digit',
                        minute: '2-digit',
                      })}
                    </span>
                  </div>

                  <div className="pt-2 flex flex-wrap items-center justify-between gap-3">
                    <p className="text-xs text-slate-500">
                      Booking ID: <span className="font-mono text-slate-400">{b.bookingId.slice(0, 8).toUpperCase()}</span>
                    </p>

                    <button
                      type="button"
                      onClick={() => handleDownloadPdf(b.bookingId)}
                      disabled={isDownloading}
                      className="inline-flex items-center gap-1.5 text-xs font-semibold px-3.5 py-2 rounded-xl bg-indigo-600/90 hover:bg-indigo-500 disabled:opacity-60 text-white transition cursor-pointer"
                    >
                      {isDownloading ? (
                        <>
                          <Loader2 className="w-3.5 h-3.5 animate-spin" />
                          <span>Downloading...</span>
                        </>
                      ) : (
                        <>
                          <Download className="w-3.5 h-3.5" />
                          <span>Download PDF</span>
                        </>
                      )}
                    </button>
                  </div>
                </div>

                {/* Perforated Seat Stub */}
                <div className="border-t sm:border-t-0 sm:border-l border-dashed border-slate-700 bg-slate-950/60 px-6 py-4 sm:py-6 flex sm:flex-col items-center justify-between sm:justify-center sm:min-w-[130px]">
                  <div className="flex items-center gap-1.5 text-xs uppercase tracking-widest text-indigo-300">
                    <Ticket className="w-3.5 h-3.5" />
                    <span>Seat</span>
                  </div>
                  <span className="text-2xl sm:text-3xl font-bold text-white sm:mt-1">
                    {b.seatNumber}
                  </span>
                </div>
              </div>
            );
          })}
        </div>
      </div>
    </div>
  );
}
