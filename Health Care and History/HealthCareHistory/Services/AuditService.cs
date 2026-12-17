using HealthCareHistory.Data;
using HealthCareHistory.Models;

namespace HealthCareHistory.Services;

public class AuditService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    public AuditService(AppDbContext db, IHttpContextAccessor http) { _db = db; _http = http; }

    public async Task Log(int? userId, string action, string? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId, Action = action, Details = details,
            Ip = _http.HttpContext?.Connection.RemoteIpAddress?.ToString()
        });
        await _db.SaveChangesAsync();
    }
}
