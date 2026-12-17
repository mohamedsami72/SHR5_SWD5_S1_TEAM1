using HealthCareHistory.Data;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

[Authorize]
public class LabController : BaseController
{
    private readonly LabStorageService _labs;
    public LabController(AppDbContext db, Loc l, AuditService a, LabStorageService labs) : base(db, l, a) { _labs = labs; }

    public async Task<IActionResult> Download(int id)
    {
        var lab = await Db.LabResults.FirstOrDefaultAsync(x => x.Id == id);
        if (lab == null || lab.StoredName == null) return NotFound();
        bool allowed = (RoleName == "Patient" && lab.PatientId == UserId)
            || (IsSpecialist && await Db.FileSessions.AnyAsync(s => s.SpecialistId == UserId && s.PatientId == lab.PatientId && s.ClosedAt == null));
        if (!allowed) return Forbid();
        var bytes = await _labs.ReadAsync(lab.StoredName);
        if (bytes == null) return NotFound();
        await Audit.Log(UserId, "LabDownloaded", $"lab={id}");
        return File(bytes, lab.ContentType ?? "application/octet-stream", lab.FileName);
    }
}
