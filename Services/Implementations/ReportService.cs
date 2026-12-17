using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointmentService;
    private readonly IVeterinaryServiceCatalog _serviceCatalog;

    public ReportService(
        ApplicationDbContext db,
        IAppointmentService appointmentService,
        IVeterinaryServiceCatalog serviceCatalog)
    {
        _db = db;
        _appointmentService = appointmentService;
        _serviceCatalog = serviceCatalog;
    }

    public async Task<IReadOnlyList<VeterinarianApiDto>> GetVeterinarianDirectoryAsync(
        string? specialty = null, int? serviceId = null)
    {
        var query = _db.Doctors
            .AsNoTracking()
            .Include(d => d.Clinic)
            .Include(d => d.Specialties)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            var term = specialty.Trim().ToLower();
            query = query.Where(d => d.Specialties.Any(s => s.Name.ToLower().Contains(term)));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(d => d.Services.Any(s => s.Id == serviceId.Value && s.IsActive));
        }

        var doctors = await query
            .OrderBy(d => d.FullName)
            .ToListAsync();

        return doctors.Select(d => new VeterinarianApiDto
        {
            Id = d.Id,
            FullName = d.FullName,
            ClinicName = d.Clinic?.Name ?? string.Empty,
            Specialties = d.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            Services = d.Services.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            WeeklyAvailability = d.Availabilities
                .OrderBy(a => a.Day)
                .ThenBy(a => a.StartTime)
                .Select(a => $"{a.Day}: {a.StartTime:HH:mm}-{a.EndTime:HH:mm}")
                .ToList()
        }).ToList();
    }

    public async Task<IReadOnlyList<AvailableVeterinarianApiDto>> GetAvailableVeterinariansAsync(
        int serviceId, DateOnly date)
    {
        var service = await _serviceCatalog.GetByIdAsync(serviceId);
        if (service == null || !service.IsActive)
            return [];

        var doctors = await _appointmentService.GetAvailableDoctorsForServiceAsync(serviceId);
        var results = new List<AvailableVeterinarianApiDto>();

        foreach (var doc in doctors)
        {
            var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, doc.Id, date);
            if (slots.Count == 0)
                continue;

            results.Add(new AvailableVeterinarianApiDto
            {
                DoctorId = doc.Id,
                FullName = doc.FullName,
                ClinicName = doc.ClinicName,
                Date = date,
                ServiceName = service.Name,
                DurationMinutes = service.DurationMinutes,
                AvailableSlots = slots.Select(s => s.Display).ToList()
            });
        }

        return results;
    }

    public async Task<IReadOnlyList<AppointmentReportItemDto>> GetAppointmentReportAsync(
        DateOnly? from = null, DateOnly? to = null)
    {
        var query = FilterAppointmentsByDate(_db.Appointments.AsNoTracking(), from, to);

        return await query
            .GroupBy(a => new { a.ServiceId, ServiceName = a.Service != null ? a.Service.Name : "-" })
            .Select(g => new AppointmentReportItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                TotalCount = g.Count(),
                PendingCount = g.Count(a => a.Status == AppointmentStatus.Pending),
                ApprovedCount = g.Count(a => a.Status == AppointmentStatus.Approved),
                CompletedCount = g.Count(a => a.Status == AppointmentStatus.Completed),
                RejectedCount = g.Count(a => a.Status == AppointmentStatus.Rejected),
                CancelledCount = g.Count(a => a.Status == AppointmentStatus.Cancelled)
            })
            .OrderByDescending(r => r.TotalCount)
            .ThenBy(r => r.ServiceName)
            .ToListAsync();
    }

    public async Task<RevenueReportDto> GetRevenueReportAsync(
        DateOnly? from = null, DateOnly? to = null)
    {
        var query = FilterAppointmentsByDate(_db.Appointments.AsNoTracking(), from, to)
            .Where(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Approved);

        // SQLite decimal sütunlarını TEXT olarak sakladığı için Sum işlemi bellek içi toplama ile yapılır
        var rows = await query
            .Select(a => new
            {
                a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : "-",
                a.Price
            })
            .ToListAsync();

        var byService = rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceRevenueItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                AppointmentCount = g.Count(),
                TotalRevenue = g.Sum(x => x.Price)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenBy(x => x.ServiceName)
            .ToList();

        return new RevenueReportDto
        {
            FromDate = from,
            ToDate = to,
            TotalAppointmentsCount = rows.Count,
            TotalRevenue = byService.Sum(x => x.TotalRevenue),
            ByService = byService
        };
    }

    private static IQueryable<Appointment> FilterAppointmentsByDate(
        IQueryable<Appointment> query, DateOnly? from, DateOnly? to)
    {
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }

        if (to.HasValue)
        {
            var endExclusive = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < endExclusive);
        }

        return query;
    }
}
