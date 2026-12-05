import { useEffect, useState } from "react";

export function IntroSplash() {
  const [leaving, setLeaving] = useState(false);
  const [removed, setRemoved] = useState(false);

  useEffect(() => {
    const exitTimer = window.setTimeout(() => {
      setLeaving(true);
    }, 1900);

    const cleanupTimer = window.setTimeout(() => {
      setRemoved(true);
    }, 2500);

    return () => {
      window.clearTimeout(exitTimer);
      window.clearTimeout(cleanupTimer);
    };
  }, []);

  if (removed) return null;

  return (
    <div
      onClick={() => setLeaving(true)}
      title="Click to skip intro"
      className={`fixed inset-0 z-50 flex cursor-pointer flex-col items-center justify-center bg-slate-950 text-white transition-all duration-600 ease-[cubic-bezier(0.22,1,0.36,1)] ${
        leaving
          ? "pointer-events-none scale-110 opacity-0"
          : "scale-100 opacity-100"
      }`}
    >
      <div className="animate-splash-pop flex flex-col items-center gap-4 px-6 text-center">
        <div className="flex h-16 w-16 items-center justify-center rounded-2xl border border-indigo-400/35 bg-indigo-500/15 text-2xl font-bold tracking-tight text-indigo-300 shadow-xl shadow-indigo-500/20">
          TE
        </div>
        <div>
          <h1 className="text-3xl font-bold tracking-tight text-white">
            TicketEngine
          </h1>
          <p className="mt-1 text-xs font-medium uppercase tracking-[0.25em] text-slate-400">
            Live Seat Booking &amp; Instant Checkout
          </p>
        </div>
        <div className="mt-2 h-1 w-44 overflow-hidden rounded-full bg-slate-800">
          <div className="animate-splash-bar h-full w-full origin-left rounded-full bg-indigo-500" />
        </div>
      </div>
    </div>
  );
}
