namespace HealthCareHistory.Models;

public class DispenseEditVm
{
    public int SessionId { get; set; }
    public int Id { get; set; }
    public string? MedicationName { get; set; }
    public string? Dose { get; set; }
    public string? Notes { get; set; }
}

public class PharmacyFileVm
{
    public AppUser Patient { get; set; } = new();
    public string NationalId { get; set; } = "";
    public List<Medication> Prescriptions { get; set; } = new();
    public List<MedicationGiven> Dispensed { get; set; } = new();
    public int SessionId { get; set; }
    public int ViewerId { get; set; }
}
