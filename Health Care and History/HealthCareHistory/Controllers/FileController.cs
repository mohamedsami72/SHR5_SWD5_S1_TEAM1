using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

[Authorize(Roles = RoleSets.Specialists)]
public class FileController : BaseController
{
    private readonly PatientFileService _files;
    private readonly LabStorageService _labs;
    private static readonly string[] AllowedExt = { ".pdf", ".png", ".jpg", ".jpeg", ".webp" };

    public FileController(AppDbContext db, Loc l, AuditService a, PatientFileService f, LabStorageService labs) : base(db, l, a)
    { _files = f; _labs = labs; }

    private Task<FileSession?> OwnOpen(int sid) =>
        Db.FileSessions.FirstOrDefaultAsync(s => s.Id == sid && s.SpecialistId == UserId && s.ClosedAt == null);

    private IActionResult Back(int sid, string key)
    {
        TempData["ok"] = L[key];
        return RedirectToAction(nameof(Open), new { id = sid });
    }

    public async Task<IActionResult> Open(int id)
    {
        var s = await OwnOpen(id);
        if (s == null)
        {
            TempData["err"] = L["err_session_closed"];
            return RedirectToAction("Index", "Scan");
        }
        var vm = await _files.BuildAsync(s.PatientId);
        vm.SessionId = s.Id;
        vm.ViewerId = UserId;
        vm.Mode = s.Mode;
        var r = RoleName;
        vm.CanEditInfo = vm.CanEditIllness = vm.CanEditMeds = r == "Doctor";
        vm.CanGive = r == "Nurse" || r == "Pharmacist";
        vm.CanLab = r == "LabDoctor";
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Close(int id)
    {
        var s = await OwnOpen(id);
        if (s != null)
        {
            s.ClosedAt = DateTime.UtcNow;
            await Db.SaveChangesAsync();
            await Audit.Log(UserId, "FileClosed", $"patient={s.PatientId}");
        }
        TempData["ok"] = L["file_closed"];
        return RedirectToAction("Index", "Scan");
    }

    [Authorize(Roles = "Doctor"), HttpPost]
    public async Task<IActionResult> SaveMedicalInfo(int sid, string? bloodType, string? chronicDiseases, string? allergies)
    {
        var s = await OwnOpen(sid);
        if (s == null) return RedirectToAction("Index", "Scan");
        var info = await Db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == s.PatientId);
        if (info == null) { info = new MedicalInfo { PatientId = s.PatientId }; Db.MedicalInfos.Add(info); }
        info.BloodType = bloodType; info.ChronicDiseases = chronicDiseases; info.Allergies = allergies;
        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "MedicalInfoSaved", $"patient={s.PatientId}");
        return Back(sid, "saved");
    }

    [Authorize(Roles = "Doctor"), HttpPost]
    public async Task<IActionResult> SaveIllness(int sid, int id, string? title, string? diagnosis, string? notes)
    {
        var s = await OwnOpen(sid);
        if (s == null) return RedirectToAction("Index", "Scan");
        if (string.IsNullOrWhiteSpace(title)) { TempData["err"] = L["err_required"]; return RedirectToAction(nameof(Open), new { id = sid }); }
        IllnessRecord? e = id > 0 ? await Db.Illnesses.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == s.PatientId) : null;
        if (e == null) { e = new IllnessRecord { PatientId = s.PatientId }; Db.Illnesses.Add(e); }
        e.Title = title.Trim(); e.Diagnosis = diagnosis; e.Notes = notes;
        e.DoctorId = UserId; e.DoctorName = User.Identity?.Name ?? "";
        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "IllnessSaved", $"patient={s.PatientId}");
        return Back(sid, "saved");
    }

    [Authorize(Roles = "Doctor"), HttpPost]
    public async Task<IActionResult> SaveMedication(int sid, int id, string? name, string? dose, string? frequency, bool isCurrent)
    {
        var s = await OwnOpen(sid);
        if (s == null) return RedirectToAction("Index", "Scan");
        if (string.IsNullOrWhiteSpace(name)) { TempData["err"] = L["err_required"]; return RedirectToAction(nameof(Open), new { id = sid }); }
        Medication? e = id > 0 ? await Db.Medications.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == s.PatientId) : null;
        if (e == null) { e = new Medication { PatientId = s.PatientId }; Db.Medications.Add(e); }
        e.Name = name.Trim(); e.Dose = dose; e.Frequency = frequency; e.IsCurrent = isCurrent;
        e.DoctorId = UserId; e.DoctorName = User.Identity?.Name ?? "";
        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "MedicationSaved", $"patient={s.PatientId}");
        return Back(sid, "saved");
    }

    [Authorize(Roles = "Nurse,Pharmacist"), HttpPost]
    public async Task<IActionResult> SaveMedGiven(int sid, int id, string? medicationName, string? dose, string? notes)
    {
        var s = await OwnOpen(sid);
        if (s == null) return RedirectToAction("Index", "Scan");
        if (string.IsNullOrWhiteSpace(medicationName)) { TempData["err"] = L["err_required"]; return RedirectToAction(nameof(Open), new { id = sid }); }
        MedicationGiven? e = null;
        if (id > 0)
        {
            e = await Db.MedicationsGiven.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == s.PatientId && x.GivenById == UserId);
            if (e == null) return Forbid();
        }
        else
        {
            e = new MedicationGiven { PatientId = s.PatientId, GivenById = UserId, GivenByName = User.Identity?.Name ?? "", GivenByRole = Enum.Parse<UserRole>(RoleName) };
            Db.MedicationsGiven.Add(e);
        }
        e.MedicationName = medicationName.Trim(); e.Dose = dose; e.Notes = notes;
        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "MedGivenSaved", $"patient={s.PatientId}");
        return Back(sid, "saved");
    }

    [Authorize(Roles = "LabDoctor"), HttpPost, RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> SaveLab(int sid, string? testName, string? summary, IFormFile? file)
    {
        var s = await OwnOpen(sid);
        if (s == null) return RedirectToAction("Index", "Scan");
        if (string.IsNullOrWhiteSpace(testName)) { TempData["err"] = L["err_required"]; return RedirectToAction(nameof(Open), new { id = sid }); }
        var lab = new LabResult { PatientId = s.PatientId, TestName = testName.Trim(), Summary = summary, LabDoctorId = UserId, LabDoctorName = User.Identity?.Name ?? "" };
        if (file != null && file.Length > 0)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (file.Length > 10 * 1024 * 1024 || !AllowedExt.Contains(ext))
            {
                TempData["err"] = L["err_file"];
                return RedirectToAction(nameof(Open), new { id = sid });
            }
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            lab.StoredName = await _labs.SaveAsync(ms.ToArray());
            lab.FileName = Path.GetFileName(file.FileName);
            lab.ContentType = ext switch { ".pdf" => "application/pdf", ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
        }
        Db.LabResults.Add(lab);
        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "LabSaved", $"patient={s.PatientId}");
        return Back(sid, "saved");
    }
}
