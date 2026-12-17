using System.Text.RegularExpressions;
using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

public class ScanController : BaseController
{
    public ScanController(AppDbContext db, Loc l, AuditService a) : base(db, l, a) { }

    [Authorize(Roles = RoleSets.Specialists)]
    public async Task<IActionResult> Index()
    {
        var rows = await (from s in Db.FileSessions
                          join u in Db.Users on s.PatientId equals u.Id
                          where s.SpecialistId == UserId && s.ClosedAt == null
                          orderby s.OpenedAt descending
                          select new OpenSessionRow { SessionId = s.Id, PatientName = u.FullName, Mode = s.Mode, OpenedAt = s.OpenedAt }).ToListAsync();
        return View(rows);
    }

    [Authorize(Roles = RoleSets.Specialists), HttpPost]
    public IActionResult Lookup(string? code)
    {
        var m = Regex.Match(code ?? "", "[0-9a-fA-F]{32}");
        if (!m.Success)
        {
            TempData["err"] = L["err_qr"];
            return RedirectToAction(nameof(Index));
        }
        return Redirect("/p/" + m.Value.ToLowerInvariant());
    }

    [HttpGet("/p/{token}")]
    public async Task<IActionResult> Public(string token)
    {
        var t = (token ?? "").ToLowerInvariant();
        var p = await Db.Users.FirstOrDefaultAsync(x => x.AccessToken == t && x.Role == UserRole.Patient && x.IsActive);
        if (p == null) return View("Invalid");

        if (User.Identity?.IsAuthenticated == true && IsSpecialist)
        {
            var s = await Db.FileSessions.FirstOrDefaultAsync(x => x.SpecialistId == UserId && x.PatientId == p.Id && x.ClosedAt == null);
            if (s == null)
            {
                s = new FileSession { PatientId = p.Id, SpecialistId = UserId, Mode = AccessMode.Scan };
                Db.FileSessions.Add(s);
                await Db.SaveChangesAsync();
                await Audit.Log(UserId, "FileOpened", $"patient={p.Id}");
            }
            return RedirectToAction("Open", "File", new { id = s.Id });
        }

        var info = await Db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == p.Id);
        var vm = new PublicSummaryVm
        {
            BloodType = info?.BloodType,
            Chronic = info?.ChronicDiseases,
            Meds = await Db.Medications.Where(x => x.PatientId == p.Id && x.IsCurrent).OrderBy(x => x.Name).ToListAsync()
        };
        return View(vm);
    }
}
