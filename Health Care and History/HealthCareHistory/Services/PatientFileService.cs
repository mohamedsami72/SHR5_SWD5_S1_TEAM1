using HealthCareHistory.Data;
using HealthCareHistory.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Services;

public class PatientFileService
{
    private readonly AppDbContext _db;
    private readonly CryptoService _crypto;
    public PatientFileService(AppDbContext db, CryptoService crypto) { _db = db; _crypto = crypto; }

    public async Task<PatientFileVm> BuildAsync(int patientId)
    {
        var p = await _db.Users.FirstAsync(x => x.Id == patientId);
        var vm = new PatientFileVm
        {
            Patient = p,
            NationalId = _crypto.DecryptString(p.NationalIdEnc),
            Info = await _db.MedicalInfos.FirstOrDefaultAsync(x => x.PatientId == patientId) ?? new MedicalInfo { PatientId = patientId },
            Illnesses = await _db.Illnesses.Where(x => x.PatientId == patientId).OrderByDescending(x => x.CreatedAt).ToListAsync(),
            Medications = await _db.Medications.Where(x => x.PatientId == patientId).OrderByDescending(x => x.CreatedAt).ToListAsync(),
            Given = await _db.MedicationsGiven.Where(x => x.PatientId == patientId).OrderByDescending(x => x.GivenAt).ToListAsync(),
            Labs = await _db.LabResults.Where(x => x.PatientId == patientId).OrderByDescending(x => x.CreatedAt).ToListAsync()
        };
        return vm;
    }
}

public class LabStorageService
{
    private readonly string _dir;
    private readonly CryptoService _crypto;
    public LabStorageService(IWebHostEnvironment env, CryptoService crypto)
    {
        _crypto = crypto;
        _dir = Path.Combine(env.ContentRootPath, "App_Data", "labs");
        Directory.CreateDirectory(_dir);
    }

    public async Task<string> SaveAsync(byte[] data)
    {
        var name = Guid.NewGuid().ToString("N") + ".bin";
        await System.IO.File.WriteAllBytesAsync(Path.Combine(_dir, name), _crypto.Encrypt(data));
        return name;
    }

    public async Task<byte[]?> ReadAsync(string storedName)
    {
        var path = Path.Combine(_dir, Path.GetFileName(storedName));
        if (!System.IO.File.Exists(path)) return null;
        return _crypto.Decrypt(await System.IO.File.ReadAllBytesAsync(path));
    }
}
