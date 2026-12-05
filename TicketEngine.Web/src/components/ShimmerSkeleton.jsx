export function EventCardShimmer({ count = 6 }) {
  return (
    <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="shimmer-grid-lines flex flex-col justify-between rounded-2xl border border-slate-800/80 bg-slate-900/60 p-5"
        >
          <div className="space-y-3 border-b border-slate-800/70 pb-4">
            <div className="shimmer-surface h-3 w-24 rounded-md" />
            <div className="shimmer-surface h-6 w-3/4 rounded-lg" />
            <div className="shimmer-surface h-4 w-1/2 rounded-md" />
          </div>

          <div className="grid grid-cols-2 divide-x divide-slate-800/70 pt-4">
            <div className="pr-3 space-y-2">
              <div className="shimmer-surface h-3 w-14 rounded" />
              <div className="shimmer-surface h-5 w-20 rounded-md" />
            </div>
            <div className="pl-3 flex items-center justify-end">
              <div className="shimmer-surface h-9 w-24 rounded-xl" />
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}

export function SeatMapShimmer({ rows = 4, cols = 5 }) {
  return (
    <div className="shimmer-grid-lines rounded-2xl border border-slate-800/80 bg-slate-900/60 p-6">
      <div className="mb-6 flex flex-col items-center gap-2 border-b border-slate-800/70 pb-5">
        <div className="shimmer-surface h-2 w-48 rounded-full" />
        <div className="shimmer-surface h-3 w-16 rounded" />
      </div>

      <div className="flex flex-col items-center gap-3">
        {Array.from({ length: rows }).map((_, rIdx) => (
          <div
            key={rIdx}
            className="flex items-center justify-center gap-3 border-b border-slate-800/40 pb-3 last:border-b-0 last:pb-0"
          >
            {Array.from({ length: cols }).map((__, cIdx) => (
              <div
                key={cIdx}
                className="shimmer-surface h-11 w-11 rounded-xl border border-slate-700/40"
              />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}

export function BookingListShimmer({ count = 3 }) {
  return (
    <div className="space-y-4">
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="flex flex-col justify-between gap-4 rounded-2xl border border-slate-800/80 bg-slate-900/60 p-5 sm:flex-row sm:items-center"
        >
          <div className="space-y-2.5 sm:border-r sm:border-slate-800/70 sm:pr-6 sm:flex-1">
            <div className="shimmer-surface h-5 w-48 rounded-lg" />
            <div className="shimmer-surface h-4 w-64 rounded-md" />
          </div>
          <div className="flex items-center justify-between gap-6 sm:justify-end">
            <div className="space-y-1.5">
              <div className="shimmer-surface h-3 w-12 rounded" />
              <div className="shimmer-surface h-5 w-16 rounded-md" />
            </div>
            <div className="shimmer-surface h-7 w-20 rounded-full" />
          </div>
        </div>
      ))}
    </div>
  );
}
