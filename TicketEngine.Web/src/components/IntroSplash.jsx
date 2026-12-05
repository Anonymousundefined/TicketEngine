import { useEffect, useState } from "react";

export function IntroSplash() {
  const [exiting, setExiting] = useState(false);
  const [removed, setRemoved] = useState(false);

  useEffect(() => {
    const exitTimer = window.setTimeout(() => {
      setExiting(true);
    }, 2050);

    const removeTimer = window.setTimeout(() => {
      setRemoved(true);
    }, 2750);

    return () => {
      window.clearTimeout(exitTimer);
      window.clearTimeout(removeTimer);
    };
  }, []);

  if (removed) return null;

  return (
    <div
      onClick={() => setExiting(true)}
      title="Click to skip"
      className={`fixed inset-0 z-50 flex cursor-pointer items-center justify-center overflow-hidden select-none ${
        exiting ? "pointer-events-none" : ""
      }`}
    >
      {/* Top & Bottom Split Curtains */}
      <div
        className={`absolute inset-x-0 top-0 h-1/2 bg-slate-950 transition-transform duration-700 ease-[cubic-bezier(0.76,0,0.24,1)] ${
          exiting ? "-translate-y-full" : "translate-y-0"
        }`}
      />
      <div
        className={`absolute inset-x-0 bottom-0 h-1/2 bg-slate-950 transition-transform duration-700 ease-[cubic-bezier(0.76,0,0.24,1)] ${
          exiting ? "translate-y-full" : "translate-y-0"
        }`}
      />

      {/* Subtle Architectural Grid & Ambient Glow */}
      <div
        className={`animate-grid-fade pointer-events-none absolute inset-0 transition-opacity duration-500 ${
          exiting ? "opacity-0" : "opacity-100"
        }`}
      >
        <div
          className="absolute inset-0 opacity-[0.07]"
          style={{
            backgroundImage:
              "linear-gradient(to right, #818cf8 1px, transparent 1px), linear-gradient(to bottom, #818cf8 1px, transparent 1px)",
            backgroundSize: "48px 48px",
            maskImage:
              "radial-gradient(circle at center, black 35%, transparent 80%)",
            WebkitMaskImage:
              "radial-gradient(circle at center, black 35%, transparent 80%)",
          }}
        />
        <div className="absolute top-1/2 left-1/2 h-80 w-80 -translate-x-1/2 -translate-y-1/2 rounded-full bg-indigo-500/20 blur-[110px]" />
      </div>

      {/* Center Stage Content */}
      <div
        className={`relative z-10 flex flex-col items-center px-6 text-center transition-all duration-500 ease-[cubic-bezier(0.22,1,0.36,1)] ${
          exiting ? "scale-95 opacity-0 blur-xs" : "scale-100 opacity-100"
        }`}
      >
        {/* Precision Ticket Emblem with Self-Drawing SVG Stroke & Shimmer */}
        <div className="animate-emblem-in relative mb-5 flex h-20 w-20 items-center justify-center overflow-hidden rounded-2xl border border-indigo-400/25 bg-slate-900/90 shadow-2xl shadow-indigo-500/20 backdrop-blur-md">
          <div className="animate-shimmer pointer-events-none absolute inset-y-0 w-10 bg-gradient-to-r from-transparent via-white/20 to-transparent" />
          <svg
            viewBox="0 0 64 64"
            className="h-11 w-11 text-indigo-400"
            fill="none"
          >
            <path
              d="M12 20a4 4 0 0 1 4-4h32a4 4 0 0 1 4 4v6a6 6 0 0 0 0 12v6a4 4 0 0 1-4 4H16a4 4 0 0 1-4-4v-6a6 6 0 0 0 0-12v-6Z"
              stroke="currentColor"
              strokeWidth="2.5"
              strokeLinecap="round"
              strokeLinejoin="round"
              strokeDasharray="220"
              className="animate-stroke-draw"
            />
            <line
              x1="25"
              y1="23"
              x2="25"
              y2="41"
              stroke="currentColor"
              strokeWidth="2"
              strokeDasharray="3 3"
              className="opacity-60"
            />
            <path
              d="M33 27h10M33 33h7"
              stroke="#a5b4fc"
              strokeWidth="2.4"
              strokeLinecap="round"
            />
          </svg>
        </div>

        {/* Masked Brand Title Reveal */}
        <div className="overflow-hidden py-1">
          <h1 className="animate-word-rise bg-gradient-to-r from-white via-indigo-100 to-indigo-300 bg-clip-text text-4xl font-extrabold tracking-tight text-transparent opacity-0 sm:text-5xl">
            TicketEngine
          </h1>
        </div>

        {/* Masked Subtitle Reveal */}
        <div className="mt-1.5 overflow-hidden">
          <p className="animate-sub-rise text-xs font-medium uppercase tracking-[0.3em] text-slate-400 opacity-0">
            Real-Time Seat Reservation
          </p>
        </div>

        {/* Hairline Precision Progress Bar */}
        <div className="mt-6 h-[2px] w-48 overflow-hidden rounded-full bg-slate-800/90">
          <div className="animate-progress-glide h-full w-full origin-left bg-gradient-to-r from-indigo-500 via-violet-400 to-indigo-300" />
        </div>
      </div>
    </div>
  );
}
