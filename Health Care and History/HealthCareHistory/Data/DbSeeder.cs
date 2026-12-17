using HealthCareHistory.Models;
using HealthCareHistory.Services;

namespace HealthCareHistory.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db, CryptoService crypto, PasswordService pwd)
    {
        if (db.Users.Any()) return;
        var pass = pwd.Hash("Pass@123");

        AppUser Make(string nid, string name, string phone, UserRole role, string? license, string? address)
        {
            return new AppUser
            {
                FullName = name, NationalIdHash = crypto.HashId(nid), NationalIdEnc = crypto.EncryptString(nid),
                Phone = phone, Address = address, PasswordHash = pass, Role = role, IsActive = true,
                AccessToken = role == UserRole.Patient ? PasswordService.RandomToken() : null,
                LicenseNumber = license
            };
        }

        var patient = Make("29001010100011", "أحمد محمد علي", "01000000001", UserRole.Patient, null, "القاهرة - مصر");
        var doctor = Make("28001010100021", "د. سارة حسن", "01000000002", UserRole.Doctor, "D-1001", null);
        var pharm = Make("28501010100031", "د. خالد إبراهيم", "01000000003", UserRole.Pharmacist, "P-2001", null);
        var nurse = Make("29501010100041", "محمود عادل", "01000000004", UserRole.Nurse, "N-3001", null);
        var lab = Make("28201010100051", "د. منى فاروق", "01000000005", UserRole.LabDoctor, "L-4001", null);
        db.Users.AddRange(patient, doctor, pharm, nurse, lab);

        void Lic(string nid, string license, UserRole role, string name) =>
            db.LicensedProfessionals.Add(new LicensedProfessional { NationalIdHash = crypto.HashId(nid), LicenseNumber = license, Role = role, FullName = name });
        Lic("28001010100021", "D-1001", UserRole.Doctor, doctor.FullName);
        Lic("28501010100031", "P-2001", UserRole.Pharmacist, pharm.FullName);
        Lic("29501010100041", "N-3001", UserRole.Nurse, nurse.FullName);
        Lic("28201010100051", "L-4001", UserRole.LabDoctor, lab.FullName);
        Lic("28101010100061", "D-1002", UserRole.Doctor, "د. هشام يوسف");
        Lic("29601010100071", "N-3002", UserRole.Nurse, "إيمان سعيد");
        Lic("28601010100081", "P-2002", UserRole.Pharmacist, "د. نادية كمال");
        Lic("28301010100091", "L-4002", UserRole.LabDoctor, "د. طارق مجدي");
        db.SaveChanges();

        db.MedicalInfos.Add(new MedicalInfo { PatientId = patient.Id, BloodType = "O+", ChronicDiseases = "سكري النوع الثاني", Allergies = "بنسلين" });
        db.Illnesses.Add(new IllnessRecord { PatientId = patient.Id, Title = "سكري النوع الثاني", Diagnosis = "ارتفاع السكر التراكمي 8.1", Notes = "متابعة كل 3 شهور", DoctorId = doctor.Id, DoctorName = doctor.FullName });
        db.Medications.Add(new Medication { PatientId = patient.Id, Name = "Metformin", Dose = "500 mg", Frequency = "مرتين يوميا", IsCurrent = true, DoctorId = doctor.Id, DoctorName = doctor.FullName });
        db.SaveChanges();
    }
}
