namespace HealthCareHistory.Models;

public class DoctorFileVm
{
    public AppUser Patient { get; set; } = new();
    public string NationalId { get; set; } = "";
    public MedicalInfo Info { get; set; } = new();
    public List<IllnessRecord> Illnesses { get; set; } = new();
    public List<Medication> Medications { get; set; } = new();
    public List<LabResult> Labs { get; set; } = new();
    public int SessionId { get; set; }
}

public class MedicalInfoEditVm
{
    public int SessionId { get; set; }
    public int PatientId { get; set; }
    public string PatientName { get; set; } = "";
    public string? BloodType { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? Allergies { get; set; }
}

public class IllnessEditVm
{
    public int SessionId { get; set; }
    public int Id { get; set; }
    public string? Title { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
}

public class PrescriptionEditVm
{
    public int SessionId { get; set; }
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public bool IsCurrent { get; set; } = true;
}
