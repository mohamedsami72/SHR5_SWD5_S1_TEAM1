using HealthCareHistory.Data;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

[Authorize(Roles = "Patient")]
public class PatientController : BaseController
{
    private readonly PatientFileService _files;
    public PatientController(AppDbContext db, Loc l, AuditService a, PatientFileService f) : base(db, l, a) { _files = f; }

    public async Task<IActionResult> Index()
    {
        var vm = await _files.BuildAsync(UserId);
        vm.ViewerId = UserId;
        vm.QrUrl = $"{Request.Scheme}://{Request.Host}/p/{vm.Patient.AccessToken}";
        vm.Notifications = await Db.Notifications.Where(n => n.UserId == UserId).OrderByDescending(n => n.CreatedAt).Take(20).ToListAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> RegenerateQr()
    {
        var u = await Db.Users.FirstAsync(x => x.Id == UserId);
        u.AccessToken = PasswordService.RandomToken();
        await Db.SaveChangesAsync();
        await Audit.Log(u.Id, "QrRegenerated");
        TempData["ok"] = L["qr_regenerated"];
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> MarkRead()
    {
        var list = await Db.Notifications.Where(n => n.UserId == UserId && !n.IsRead).ToListAsync();
        foreach (var n in list) n.IsRead = true;
        await Db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
