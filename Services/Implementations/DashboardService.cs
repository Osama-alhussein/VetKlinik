using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Dashboard;

namespace VetKlinik.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
    {
        var pendingList = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Pending)
            .OrderBy(a => a.StartTime)
            .Take(8)
            .Select(a => new AppointmentListItemDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor != null ? a.Doctor.FullName : string.Empty,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status
            })
            .ToListAsync();

        return new AdminDashboardViewModel
        {
            TotalUsers = await _db.Users.CountAsync(),
            TotalPets = await _db.Pets.CountAsync(),
            TotalVeterinarians = await _db.Doctors.CountAsync(),
            TotalServices = await _db.Services.CountAsync(),
            TotalAppointments = await _db.Appointments.CountAsync(),
            PendingAppointments = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            RecentPendingAppointments = pendingList
        };
    }

    public async Task<VeterinerDashboardViewModel> GetVeterinerDashboardAsync(string userId)
    {
        var doctor = await _db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor == null)
        {
            return new VeterinerDashboardViewModel
            {
                DoctorName = "Veteriner Hekim"
            };
        }

        var now = DateTime.Now;
        var baseQuery = _db.Appointments
            .AsNoTracking()
            .Where(a => a.DoctorId == doctor.Id);

        var assignedCount = await baseQuery.CountAsync();
        var pendingCount = await baseQuery.CountAsync(a => a.Status == AppointmentStatus.Pending);
        var upcomingCount = await baseQuery.CountAsync(a =>
            a.StartTime >= now &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        var pendingList = await baseQuery
            .Where(a => a.Status == AppointmentStatus.Pending)
            .OrderBy(a => a.StartTime)
            .Take(8)
            .Select(a => new AppointmentListItemDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                DoctorId = a.DoctorId,
                DoctorName = doctor.FullName,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status
            })
            .ToListAsync();

        var upcomingList = await baseQuery
            .Where(a => a.StartTime >= now &&
                        (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .OrderBy(a => a.StartTime)
            .Take(8)
            .Select(a => new AppointmentListItemDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                DoctorId = a.DoctorId,
                DoctorName = doctor.FullName,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status
            })
            .ToListAsync();

        return new VeterinerDashboardViewModel
        {
            DoctorName = doctor.FullName,
            AssignedAppointmentsCount = assignedCount,
            PendingApprovalsCount = pendingCount,
            UpcomingAppointmentsCount = upcomingCount,
            PendingAppointments = pendingList,
            UpcomingAppointments = upcomingList
        };
    }

    public async Task<MemberDashboardViewModel> GetMemberDashboardAsync(string userId)
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(DateTime.Today);

        var pets = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .Select(p => new PetListItemDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath
            })
            .ToListAsync();

        var upcomingAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Pet != null &&
                        a.Pet.OwnerId == userId &&
                        a.StartTime >= now &&
                        (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .OrderBy(a => a.StartTime)
            .Take(6)
            .Select(a => new AppointmentListItemDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor != null ? a.Doctor.FullName : string.Empty,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status
            })
            .ToListAsync();

        var upcomingApptsCount = await _db.Appointments.CountAsync(a =>
            a.Pet != null &&
            a.Pet.OwnerId == userId &&
            a.StartTime >= now &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        var upcomingVaccinesRaw = await _db.VaccineRecords
            .AsNoTracking()
            .Where(v => v.Pet != null &&
                        v.Pet.OwnerId == userId &&
                        v.NextDoseDate.HasValue &&
                        v.NextDoseDate.Value >= today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => new
            {
                v.Id,
                v.PetId,
                PetName = v.Pet != null ? v.Pet.Name : string.Empty,
                v.VaccineName,
                v.DateGiven,
                v.NextDoseDate
            })
            .ToListAsync();

        var upcomingVaccines = upcomingVaccinesRaw.Select(v => new VaccineRecordDto
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.PetName,
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDoseDate = v.NextDoseDate,
            IsUpcoming = true,
            DaysUntilNextDose = v.NextDoseDate!.Value.DayNumber - today.DayNumber
        }).ToList();

        return new MemberDashboardViewModel
        {
            RegisteredPetsCount = pets.Count,
            UpcomingAppointmentsCount = upcomingApptsCount,
            UpcomingVaccinationsCount = upcomingVaccines.Count,
            Pets = pets,
            UpcomingAppointments = upcomingAppointments,
            UpcomingVaccinations = upcomingVaccines
        };
    }
}
