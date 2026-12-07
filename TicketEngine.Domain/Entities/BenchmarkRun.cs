namespace TicketEngine.Domain.Entities;

public class BenchmarkRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Label { get; set; } = string.Empty;
    public string Environment { get; set; } = "Local";
    public int VUs { get; set; }
    public int TotalRequests { get; set; }
    public double RequestsPerSecond { get; set; }
    public double P50Ms { get; set; }
    public double P95Ms { get; set; }
    public double P99Ms { get; set; }
    public double MaxMs { get; set; }
    public int SuccessCount { get; set; }
    public int ConflictCount { get; set; }
    public int ServerErrorCount { get; set; }
    public int DoubleBookingsDetected { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
