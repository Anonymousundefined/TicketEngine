using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketEngine.Domain.Entities;
using TicketEngine.Infrastructure.Persistence;

namespace TicketEngine.API.Controllers;

[ApiController]
[Route("api/admin/benchmarks")]
[Authorize(Roles = "Admin")]
public class AdminBenchmarksController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminBenchmarksController(AppDbContext db)
    {
        _db = db;
    }

    public record CreateBenchmarkRunRequest(
        string Label,
        string? Environment,
        int VUs,
        int TotalRequests,
        double RequestsPerSecond,
        double P50Ms,
        double P95Ms,
        double P99Ms,
        double MaxMs,
        int SuccessCount,
        int ConflictCount,
        int ServerErrorCount
    );

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var runs = await _db.BenchmarkRuns
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);

        object? comparison = null;
        if (runs.Count >= 2)
        {
            var latest = runs[0];
            var baseline = runs[^1];

            double? p95DeltaPct = baseline.P95Ms > 0
                ? Math.Round(((baseline.P95Ms - latest.P95Ms) / baseline.P95Ms) * 100.0, 2)
                : null;

            double? rpsDeltaPct = baseline.RequestsPerSecond > 0
                ? Math.Round(((latest.RequestsPerSecond - baseline.RequestsPerSecond) / baseline.RequestsPerSecond) * 100.0, 2)
                : null;

            comparison = new
            {
                baselineId = baseline.Id,
                baselineLabel = baseline.Label,
                latestId = latest.Id,
                latestLabel = latest.Label,
                p95ReductionPct = p95DeltaPct,
                rpsGainPct = rpsDeltaPct
            };
        }

        return Ok(new { data = runs, comparison });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBenchmarkRunRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Label))
            return BadRequest(new { message = "Benchmark label is required." });

        var duplicateSeats = await _db.Bookings
            .AsNoTracking()
            .GroupBy(b => b.SeatId)
            .Where(g => g.Count() > 1)
            .CountAsync(ct);

        var run = new BenchmarkRun
        {
            Label = req.Label.Trim(),
            Environment = string.IsNullOrWhiteSpace(req.Environment) ? "Local" : req.Environment.Trim(),
            VUs = Math.Max(1, req.VUs),
            TotalRequests = Math.Max(0, req.TotalRequests),
            RequestsPerSecond = Math.Round(req.RequestsPerSecond, 2),
            P50Ms = Math.Round(req.P50Ms, 2),
            P95Ms = Math.Round(req.P95Ms, 2),
            P99Ms = Math.Round(req.P99Ms, 2),
            MaxMs = Math.Round(req.MaxMs, 2),
            SuccessCount = Math.Max(0, req.SuccessCount),
            ConflictCount = Math.Max(0, req.ConflictCount),
            ServerErrorCount = Math.Max(0, req.ServerErrorCount),
            DoubleBookingsDetected = duplicateSeats,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.BenchmarkRuns.Add(run);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAll), new { id = run.Id }, new { data = run });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var run = await _db.BenchmarkRuns.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (run is null) return NotFound();

        _db.BenchmarkRuns.Remove(run);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
