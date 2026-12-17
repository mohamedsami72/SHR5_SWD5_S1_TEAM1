using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

public class EmergencyController : BaseController
{
    private readonly CryptoService _crypto;
    private readonly PasswordService _pwd;
    public EmergencyController(AppDbContext db, Loc l, AuditService a, CryptoService c, PasswordService p) : base(db, l, a) { _crypto = c; _pwd = p; }

    [HttpGet] public IActionResult Index() => View();

    [HttpPost]
    public IActionResult Index(string? patientNid)
    {
        var nid = (patientNid ?? "").Replace(" ", "").Trim();
        if (nid.Length != 14 || !nid.All(char.IsDigit))
        {
            ModelState.AddModelError(string.Empty, L["err_nid"]);
            return View();
        }
        TempData["emNid"] = nid;
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (TempData.Peek("emNid") == null) return RedirectToAction(nameof(Index));
        return View(new LoginVm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm m)
    {
        var patientNid = TempData.Peek("emNid") as string;
        if (patientNid == null) return RedirectToAction(nameof(Index));

        var nurseHash = _crypto.HashId((m.NationalId ?? "").Replace(" ", ""));
        var nurse = await Db.Users.FirstOrDefaultAsync(x => x.NationalIdHash == nurseHash && x.Role == UserRole.Nurse && x.IsActive);
        if (nurse == null || !_pwd.Verify(m.Password ?? "", nurse.PasswordHash))
        {
            await Audit.Log(nurse?.Id, "EmergencyLoginFailed");
            TempData.Keep("emNid");
            ModelState.AddModelError(string.Empty, L["err_em_login"]);
            return View(new LoginVm());
        }
        var patientHash = _crypto.HashId(patientNid);
        var patient = await Db.Users.FirstOrDefaultAsync(x => x.NationalIdHash == patientHash && x.Role == UserRole.Patient && x.IsActive);
        if (patient == null)
        {
            TempData.Remove("emNid");
            TempData["err"] = L["err_patient_not_found"];
            return RedirectToAction(nameof(Index));
        }

        await SignInAsync(nurse);
        var s = await Db.FileSessions.FirstOrDefaultAsync(x => x.SpecialistId == nurse.Id && x.PatientId == patient.Id && x.ClosedAt == null);
        if (s == null)
        {
            s = new FileSession { PatientId = patient.Id, SpecialistId = nurse.Id, Mode = AccessMode.Emergency };
            Db.FileSessions.Add(s);
        }
        var when = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        Db.Notifications.Add(new Notification
        {
            UserId = patient.Id,
            MessageAr = $"تم فتح ملفك في وضع الطوارئ بواسطة المسعف {nurse.FullName} ({when}).",
            MessageEn = $"Your file was opened in Emergency Mode by paramedic/nurse {nurse.FullName} ({when})."
        });
        await Db.SaveChangesAsync();
        await Audit.Log(nurse.Id, "EmergencyAccess", $"patient={patient.Id}");
        TempData.Remove("emNid");
        if (nurse.MustChangePassword) return RedirectToAction("ChangePassword", "Account");
        return RedirectToAction("Open", "File", new { id = s.Id });
    }
}
