using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccineRecord> VaccineRecords => Set<VaccineRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // Identity tabloları için şart

        // Para / kilo alanları
        b.Entity<Service>().Property(s => s.Price).HasPrecision(10, 2);
        b.Entity<Appointment>().Property(a => a.Price).HasPrecision(10, 2);
        b.Entity<Pet>().Property(p => p.WeightKg).HasPrecision(6, 2);

        // Klinik -> Hizmet / Veteriner
        b.Entity<Service>().HasOne(s => s.Clinic).WithMany(c => c.Services)
            .HasForeignKey(s => s.ClinicId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Doctor>().HasOne(d => d.Clinic).WithMany(c => c.Doctors)
            .HasForeignKey(d => d.ClinicId).OnDelete(DeleteBehavior.Restrict);

        // Veteriner <-> Identity kullanıcısı (1-1)
        b.Entity<Doctor>().HasOne(d => d.User).WithOne()
            .HasForeignKey<Doctor>(d => d.UserId).OnDelete(DeleteBehavior.Restrict);

        // Çoka-çok ilişkiler (EF Core ara tabloyu kendisi oluşturur)
        b.Entity<Doctor>().HasMany(d => d.Specialties).WithMany(s => s.Doctors);
        b.Entity<Doctor>().HasMany(d => d.Services).WithMany(s => s.Doctors);

        b.Entity<Specialty>().HasIndex(s => s.Name).IsUnique();

        // Müsaitlik ve aşı kayıtları, sahibi silinince birlikte silinir
        b.Entity<DoctorAvailability>().HasOne(a => a.Doctor).WithMany(d => d.Availabilities)
            .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<VaccineRecord>().HasOne(v => v.Pet).WithMany(p => p.VaccineRecords)
            .HasForeignKey(v => v.PetId).OnDelete(DeleteBehavior.Cascade);

        // Hayvan sahibi
        b.Entity<Pet>().HasOne(p => p.Owner).WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);

        // Randevu: geçmiş kayıt yanlışlıkla silinmesin diye Restrict
        b.Entity<Appointment>().HasOne(a => a.Pet).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Appointment>().HasOne(a => a.Service).WithMany(s => s.Appointments)
            .HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Appointment>().HasOne(a => a.Doctor).WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);

        // Muayene notu (randevu başına en fazla 1 adet)
        b.Entity<ExaminationNote>().HasOne(e => e.Appointment).WithOne(a => a.ExaminationNote)
            .HasForeignKey<ExaminationNote>(e => e.AppointmentId).OnDelete(DeleteBehavior.Cascade);

        // Çakışma ve aşı takvimi sorguları için indeksler
        b.Entity<Appointment>().HasIndex(a => new { a.DoctorId, a.StartTime });
        b.Entity<VaccineRecord>().HasIndex(v => new { v.PetId, v.NextDoseDate });
    }
}
