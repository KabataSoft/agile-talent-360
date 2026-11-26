namespace AgileTalent360.WebApi.Models;

public class HealthCheckResponse
{
    public string Status { get; set; } = "Healthy";
    public string Service { get; set; } = "Agile Talent 360 API";
    public string Client { get; set; } = "Agile Talent Partner S.A.";
    public string Country { get; set; } = "Costa Rica";
    public string Timestamp { get; set; } = DateTime.UtcNow.ToString("o");
    public string Environment { get; set; } = "Development";
    public DatabaseHealth Database { get; set; } = new();
    public Dictionary<string, string> Modules { get; set; } = new();
}

public class DatabaseHealth
{
    public bool Connected { get; set; }
    public string Provider { get; set; } = "PostgreSQL (Npgsql / EF Core)";
    public string? LatencyMs { get; set; }
    public string? ErrorMessage { get; set; }
}
