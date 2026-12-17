namespace HealthCareHistory.Models;

public enum UserRole { Patient = 1, Doctor = 2, Pharmacist = 3, Nurse = 4, LabDoctor = 5 }
public enum AccessMode { Scan = 1, Emergency = 2 }

public class AppUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string NationalIdHash { get; set; } = "";
    public string NationalIdEnc { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Address { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public string? AccessToken { get; set; }
    public string? LicenseNumber { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class LicensedProfessional
{
    public int Id { get; set; }
    public string NationalIdHash { get; set; } = "";
    public string LicenseNumber { get; set; } = "";
    public UserRole Role { get; set; }
    public string FullName { get; set; } = "";
}

public class IllnessRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string Title { get; set; } = "";
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Medication
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string Name { get; set; } = "";
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public bool IsCurrent { get; set; } = true;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MedicationGiven
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string MedicationName { get; set; } = "";
    public string? Dose { get; set; }
    public string? Notes { get; set; }
    public int GivenById { get; set; }
    public string GivenByName { get; set; } = "";
    public UserRole GivenByRole { get; set; }
    public DateTime GivenAt { get; set; } = DateTime.UtcNow;
}

public class LabResult
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string TestName { get; set; } = "";
    public string? Summary { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public string? StoredName { get; set; }
    public int LabDoctorId { get; set; }
    public string LabDoctorName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MedicalInfo
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public string? BloodType { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? Allergies { get; set; }
}

public class FileSession
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int SpecialistId { get; set; }
    public AccessMode Mode { get; set; }
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string MessageAr { get; set; } = "";
    public string MessageEn { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Action { get; set; } = "";
    public string? Details { get; set; }
    public string? Ip { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class PhoneVerification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CodeHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public bool Used { get; set; }
}

public class PasswordReset
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TempHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public bool Used { get; set; }
}

public class SmsMessage
{
    public int Id { get; set; }
    public string Phone { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
