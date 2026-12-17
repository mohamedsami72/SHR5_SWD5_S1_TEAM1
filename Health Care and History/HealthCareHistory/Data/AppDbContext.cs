using HealthCareHistory.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthCareHistory.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<LicensedProfessional> LicensedProfessionals => Set<LicensedProfessional>();
    public DbSet<IllnessRecord> Illnesses => Set<IllnessRecord>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<MedicationGiven> MedicationsGiven => Set<MedicationGiven>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<MedicalInfo> MedicalInfos => Set<MedicalInfo>();
    public DbSet<FileSession> FileSessions => Set<FileSession>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<PhoneVerification> PhoneVerifications => Set<PhoneVerification>();
    public DbSet<PasswordReset> PasswordResets => Set<PasswordReset>();
    public DbSet<SmsMessage> SmsMessages => Set<SmsMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().Property(x => x.NationalIdHash).HasMaxLength(64);
        b.Entity<AppUser>().HasIndex(x => x.NationalIdHash).IsUnique();
        b.Entity<AppUser>().Property(x => x.AccessToken).HasMaxLength(64);
        b.Entity<AppUser>().HasIndex(x => x.AccessToken);
        b.Entity<LicensedProfessional>().Property(x => x.NationalIdHash).HasMaxLength(64);
        b.Entity<LicensedProfessional>().Property(x => x.LicenseNumber).HasMaxLength(50);
        b.Entity<MedicalInfo>().HasIndex(x => x.PatientId).IsUnique();
    }
}
