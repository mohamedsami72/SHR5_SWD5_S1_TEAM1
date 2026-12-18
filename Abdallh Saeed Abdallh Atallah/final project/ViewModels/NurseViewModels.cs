namespace HealthCareHistory.Models;

public class AdministerEditVm
{
    public int SessionId { get; set; }
    public int Id { get; set; }
    public string? MedicationName { get; set; }
    public string? Dose { get; set; }
    public string? Notes { get; set; }
}

public class NurseFileVm
{
    public AppUser Patient { get; set; } = new();
    public string NationalId { get; set; } = "";
    public MedicalInfo Info { get; set; } = new();
    public List<Medication> CurrentMedications { get; set; } = new();
    public List<MedicationGiven> AdministrationHistory { get; set; } = new();
    public int SessionId { get; set; }
    public int ViewerId { get; set; }
}
