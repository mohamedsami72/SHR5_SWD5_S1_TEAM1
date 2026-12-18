using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

[Authorize(Roles = "Nurse")]
public class NurseController : BaseController
{
    private readonly CryptoService _crypto;

    public NurseController(AppDbContext db, Loc l, AuditService a, CryptoService crypto) : base(db, l, a)
    {
        _crypto = crypto;
    }

    private Task<FileSession?> OwnOpenSession(int sessionId) =>
        Db.FileSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.SpecialistId == UserId && s.ClosedAt == null);

    public async Task<IActionResult> Open(int id)
    {
        var session = await OwnOpenSession(id);
        if (session == null)
        {
            TempData["err"] = L["err_session_closed"];
            return RedirectToAction("Index", "Scan");
        }

        var patient = await Db.Users.FirstAsync(x => x.Id == session.PatientId);
        var vm = new NurseFileVm
        {
            Patient = patient,
            NationalId = _crypto.DecryptString(patient.NationalIdEnc),
            Info = await Db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == session.PatientId) ?? new MedicalInfo { PatientId = session.PatientId },
            CurrentMedications = await Db.Medications.Where(x => x.PatientId == session.PatientId && x.IsCurrent)
                .OrderBy(x => x.Name).ToListAsync(),
            AdministrationHistory = await Db.MedicationsGiven.Where(x => x.PatientId == session.PatientId && x.GivenByRole == UserRole.Nurse)
                .OrderByDescending(x => x.GivenAt).ToListAsync(),
            SessionId = session.Id,
            ViewerId = UserId
        };
        ViewData["Mode"] = session.Mode;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Administer(int sid, int id = 0)
    {
        var session = await OwnOpenSession(sid);
        if (session == null) return RedirectToAction("Index", "Scan");

        MedicationGiven? record = null;
        if (id > 0)
        {
            record = await Db.MedicationsGiven.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == session.PatientId && x.GivenById == UserId && x.GivenByRole == UserRole.Nurse);
            if (record == null) return Forbid();
        }

        return View(new AdministerEditVm
        {
            SessionId = session.Id,
            Id = record?.Id ?? 0,
            MedicationName = record?.MedicationName,
            Dose = record?.Dose,
            Notes = record?.Notes
        });
    }

    [HttpPost]
    public async Task<IActionResult> Administer(AdministerEditVm m)
    {
        var session = await OwnOpenSession(m.SessionId);
        if (session == null) return RedirectToAction("Index", "Scan");

        if (string.IsNullOrWhiteSpace(m.MedicationName))
            ModelState.AddModelError(nameof(m.MedicationName), L["err_required"]);

        if (!ModelState.IsValid) return View(m);

        MedicationGiven? record = null;
        if (m.Id > 0)
        {
            record = await Db.MedicationsGiven.FirstOrDefaultAsync(x => x.Id == m.Id && x.PatientId == session.PatientId && x.GivenById == UserId && x.GivenByRole == UserRole.Nurse);
            if (record == null) return Forbid();
        }
        else
        {
            record = new MedicationGiven
            {
                PatientId = session.PatientId,
                GivenById = UserId,
                GivenByName = User.Identity?.Name ?? "",
                GivenByRole = UserRole.Nurse
            };
            Db.MedicationsGiven.Add(record);
        }

        record.MedicationName = m.MedicationName!.Trim();
        record.Dose = string.IsNullOrWhiteSpace(m.Dose) ? null : m.Dose.Trim();
        record.Notes = string.IsNullOrWhiteSpace(m.Notes) ? null : m.Notes.Trim();

        await Db.SaveChangesAsync();
        await Audit.Log(UserId, m.Id > 0 ? "AdministrationUpdated" : "AdministrationRecorded", $"patient={session.PatientId};medicationGiven={record.Id}");
        TempData["ok"] = L["saved"];
        return RedirectToAction(nameof(Open), new { id = session.Id });
    }
}
