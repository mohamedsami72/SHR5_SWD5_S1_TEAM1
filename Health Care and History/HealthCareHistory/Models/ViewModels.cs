namespace HealthCareHistory.Models;

public class LoginVm { public string? NationalId { get; set; } public string? Password { get; set; } }
public class RegisterPatientVm
{
    public string? NationalId { get; set; } public string? FullName { get; set; }
    public string? Phone { get; set; } public string? Address { get; set; }
    public string? Password { get; set; } public string? Confirm { get; set; }
}
public class RegisterSpecialistVm
{
    public string? NationalId { get; set; } public string? Phone { get; set; }
    public UserRole Role { get; set; } = UserRole.Doctor;
    public string? LicenseNumber { get; set; }
    public string? Password { get; set; } public string? Confirm { get; set; }
}
public class VerifyVm { public string? Code { get; set; } }
public class ForgotVm { public string? NationalId { get; set; } public string? Phone { get; set; } }
public class ChangePasswordVm { public string? CurrentPassword { get; set; } public string? NewPassword { get; set; } public string? Confirm { get; set; } }
public class ChangePhoneVm { public string? Password { get; set; } public string? NewPhone { get; set; } }

public class OpenSessionRow
{
    public int SessionId { get; set; } public string PatientName { get; set; } = "";
    public AccessMode Mode { get; set; } public DateTime OpenedAt { get; set; }
}

public class PublicSummaryVm
{
    public string? BloodType { get; set; }
    public string? Chronic { get; set; }
    public List<Medication> Meds { get; set; } = new();
}

public class PatientFileVm
{
    public AppUser Patient { get; set; } = new();
    public string NationalId { get; set; } = "";
    public MedicalInfo Info { get; set; } = new();
    public List<IllnessRecord> Illnesses { get; set; } = new();
    public List<Medication> Medications { get; set; } = new();
    public List<MedicationGiven> Given { get; set; } = new();
    public List<LabResult> Labs { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
    public int SessionId { get; set; }
    public int ViewerId { get; set; }
    public AccessMode? Mode { get; set; }
    public bool CanEditInfo { get; set; }
    public bool CanEditIllness { get; set; }
    public bool CanEditMeds { get; set; }
    public bool CanGive { get; set; }
    public bool CanLab { get; set; }
    public string? QrUrl { get; set; }
}
