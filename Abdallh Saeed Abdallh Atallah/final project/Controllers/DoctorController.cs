using HealthCareHistory.Data;
using HealthCareHistory.Models;
using HealthCareHistory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController : BaseController
{
    private readonly PatientFileService _files;
    private static readonly string[] AllowedBloodTypes = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };

    public DoctorController(AppDbContext db, Loc l, AuditService a, PatientFileService files) : base(db, l, a)
    {
        _files = files;
    }

    private Task<FileSession?> OwnOpenSession(int sessionId) =>
        Db.FileSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.SpecialistId == UserId && s.ClosedAt == null);

    private IActionResult BackToSession(int sid, string key)
    {
        TempData[key.StartsWith("err_") ? "err" : "ok"] = L[key];
        return RedirectToAction(nameof(Open), new { id = sid });
    }

    public async Task<IActionResult> Open(int id)
    {
        var session = await OwnOpenSession(id);
        if (session == null)
        {
            TempData["err"] = L["err_session_closed"];
            return RedirectToAction("Index", "Scan");
        }

        var file = await _files.BuildAsync(session.PatientId);
        var vm = new DoctorFileVm
        {
            Patient = file.Patient,
            NationalId = file.NationalId,
            Info = file.Info,
            Illnesses = file.Illnesses,
            Medications = file.Medications,
            Labs = file.Labs,
            SessionId = session.Id
        };
        ViewData["Mode"] = session.Mode;
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> EditMedicalInfo(int sid)
    {
        var session = await OwnOpenSession(sid);
        if (session == null) return RedirectToAction("Index", "Scan");

        var patient = await Db.Users.FirstAsync(x => x.Id == session.PatientId);
        var info = await Db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == session.PatientId) ?? new MedicalInfo { PatientId = session.PatientId };
        return View(new MedicalInfoEditVm
        {
            SessionId = session.Id,
            PatientId = session.PatientId,
            PatientName = patient.FullName,
            BloodType = info.BloodType,
            ChronicDiseases = info.ChronicDiseases,
            Allergies = info.Allergies
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditMedicalInfo(MedicalInfoEditVm m)
    {
        var session = await OwnOpenSession(m.SessionId);
        if (session == null) return RedirectToAction("Index", "Scan");

        var bloodType = (m.BloodType ?? "").Trim();
        if (!string.IsNullOrEmpty(bloodType) && !AllowedBloodTypes.Contains(bloodType))
        {
            ModelState.AddModelError(nameof(m.BloodType), L["err_required"]);
        }

        if (!ModelState.IsValid)
        {
            var patient = await Db.Users.FirstAsync(x => x.Id == session.PatientId);
            m.PatientName = patient.FullName;
            m.PatientId = session.PatientId;
            return View(m);
        }

        var info = await Db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == session.PatientId);
        if (info == null)
        {
            info = new MedicalInfo { PatientId = session.PatientId };
            Db.MedicalInfos.Add(info);
        }

        info.BloodType = string.IsNullOrWhiteSpace(bloodType) ? null : bloodType;
        info.ChronicDiseases = string.IsNullOrWhiteSpace(m.ChronicDiseases) ? null : m.ChronicDiseases.Trim();
        info.Allergies = string.IsNullOrWhiteSpace(m.Allergies) ? null : m.Allergies.Trim();

        await Db.SaveChangesAsync();
        await Audit.Log(UserId, "MedicalInfoUpdated", $"patient={session.PatientId};bloodType={info.BloodType}");
        return BackToSession(session.Id, "saved");
    }

    [HttpGet]
    public async Task<IActionResult> EditIllness(int sid, int id = 0)
    {
        var session = await OwnOpenSession(sid);
        if (session == null) return RedirectToAction("Index", "Scan");

        IllnessRecord? illness = null;
        if (id > 0)
        {
            illness = await Db.Illnesses.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == session.PatientId);
            if (illness == null) return NotFound();
        }

        return View(new IllnessEditVm
        {
            SessionId = session.Id,
            Id = illness?.Id ?? 0,
            Title = illness?.Title,
            Diagnosis = illness?.Diagnosis,
            Notes = illness?.Notes
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditIllness(IllnessEditVm m)
    {
        var session = await OwnOpenSession(m.SessionId);
        if (session == null) return RedirectToAction("Index", "Scan");

        if (string.IsNullOrWhiteSpace(m.Title))
            ModelState.AddModelError(nameof(m.Title), L["err_required"]);

        if (!ModelState.IsValid) return View(m);

        IllnessRecord? illness = null;
        if (m.Id > 0)
        {
            illness = await Db.Illnesses.FirstOrDefaultAsync(x => x.Id == m.Id && x.PatientId == session.PatientId);
            if (illness == null) return NotFound();
        }
        else
        {
            illness = new IllnessRecord { PatientId = session.PatientId };
            Db.Illnesses.Add(illness);
        }

        illness.Title = m.Title!.Trim();
        illness.Diagnosis = string.IsNullOrWhiteSpace(m.Diagnosis) ? null : m.Diagnosis.Trim();
        illness.Notes = string.IsNullOrWhiteSpace(m.Notes) ? null : m.Notes.Trim();
        illness.DoctorId = UserId;
        illness.DoctorName = User.Identity?.Name ?? "";

        await Db.SaveChangesAsync();
        await Audit.Log(UserId, m.Id > 0 ? "IllnessUpdated" : "IllnessCreated", $"patient={session.PatientId};illness={illness.Id}");
        return BackToSession(session.Id, "saved");
    }

    [HttpGet]
    public async Task<IActionResult> EditPrescription(int sid, int id = 0)
    {
        var session = await OwnOpenSession(sid);
        if (session == null) return RedirectToAction("Index", "Scan");

        Medication? med = null;
        if (id > 0)
        {
            med = await Db.Medications.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == session.PatientId);
            if (med == null) return NotFound();
        }

        return View(new PrescriptionEditVm
        {
            SessionId = session.Id,
            Id = med?.Id ?? 0,
            Name = med?.Name,
            Dose = med?.Dose,
            Frequency = med?.Frequency,
            IsCurrent = med?.IsCurrent ?? true
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditPrescription(PrescriptionEditVm m)
    {
        var session = await OwnOpenSession(m.SessionId);
        if (session == null) return RedirectToAction("Index", "Scan");

        if (string.IsNullOrWhiteSpace(m.Name))
            ModelState.AddModelError(nameof(m.Name), L["err_required"]);

        if (!ModelState.IsValid) return View(m);

        Medication? med = null;
        if (m.Id > 0)
        {
            med = await Db.Medications.FirstOrDefaultAsync(x => x.Id == m.Id && x.PatientId == session.PatientId);
            if (med == null) return NotFound();
        }
        else
        {
            med = new Medication { PatientId = session.PatientId };
            Db.Medications.Add(med);
        }

        med.Name = m.Name!.Trim();
        med.Dose = string.IsNullOrWhiteSpace(m.Dose) ? null : m.Dose.Trim();
        med.Frequency = string.IsNullOrWhiteSpace(m.Frequency) ? null : m.Frequency.Trim();
        med.IsCurrent = m.IsCurrent;
        med.DoctorId = UserId;
        med.DoctorName = User.Identity?.Name ?? "";

        await Db.SaveChangesAsync();
        await Audit.Log(UserId, m.Id > 0 ? "PrescriptionUpdated" : "PrescriptionCreated", $"patient={session.PatientId};medication={med.Id}");
        return BackToSession(session.Id, "saved");
    }
}
