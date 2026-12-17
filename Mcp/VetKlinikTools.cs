using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Mcp;

/// <summary>
/// Veteriner kliniği işlevlerini yapay zekâ asistanlarına sunan MCP araçları.
/// Tüm iş kuralları ve sahiplik kontrolleri paylaşılan servis katmanı üzerinden çalışır.
/// </summary>
[McpServerToolType]
public class VetKlinikTools
{
    private readonly IReportService _reportService;
    private readonly IVeterinaryServiceCatalog _serviceCatalog;
    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;
    private readonly IAppointmentService _appointmentService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetKlinikTools(
        IReportService reportService,
        IVeterinaryServiceCatalog serviceCatalog,
        IPetService petService,
        IVaccineService vaccineService,
        IAppointmentService appointmentService,
        IHttpContextAccessor httpContextAccessor)
    {
        _reportService = reportService;
        _serviceCatalog = serviceCatalog;
        _petService = petService;
        _vaccineService = vaccineService;
        _appointmentService = appointmentService;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<object> GetAvailableSlotsAsync(
        [Description("Hizmet ID (pozitif tam sayı)")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, örn. 2026-12-21)")] string tarih)
    {
        if (hizmetId <= 0)
            return new { success = false, error = "hizmetId sıfırdan büyük olmalıdır." };

        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            return new { success = false, error = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz." };

        if (parsedDate < DateOnly.FromDateTime(DateTime.Today))
            return new { success = false, error = "Geçmiş bir tarih için uygun saat sorgulanamaz." };

        var service = await _serviceCatalog.GetByIdAsync(hizmetId);
        if (service == null || !service.IsActive)
            return new { success = false, error = $"ID={hizmetId} olan aktif bir hizmet bulunamadı." };

        var availableVets = await _reportService.GetAvailableVeterinariansAsync(hizmetId, parsedDate);
        if (availableVets.Count == 0)
        {
            return new
            {
                success = true,
                service = new { service.Id, service.Name, service.DurationMinutes, service.Price },
                date = parsedDate.ToString("yyyy-MM-dd"),
                veterinarians = Array.Empty<object>(),
                message = "Seçilen tarih ve hizmet için uygun hekim veya boş saat bulunamadı."
            };
        }

        return new
        {
            success = true,
            service = new { service.Id, service.Name, service.DurationMinutes, service.Price },
            date = parsedDate.ToString("yyyy-MM-dd"),
            veterinarians = availableVets.Select(v => new
            {
                v.DoctorId,
                v.FullName,
                v.ClinicName,
                v.AvailableSlots
            })
        };
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yetkili kullanıcının evcil hayvanının geçmiş aşı kayıtlarını ve yaklaşan aşı tarihlerini döndürür.")]
    public async Task<object> GetVaccineScheduleAsync(
        [Description("Evcil hayvanın adı (örn. Pamuk)")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return new { success = false, error = "hayvanAdi parametresi boş olamaz." };

        var (userId, isAdmin, isVet) = GetCurrentUserContext();
        if (string.IsNullOrEmpty(userId))
            return new { success = false, error = "Kimlik doğrulaması gerekli." };

        var targetName = hayvanAdi.Trim();

        // Kullanıcının yetkili olduğu aşı kayıtlarından hayvan adına göre filtrele (IDOR korumalı)
        var allHistory = await _vaccineService.GetHistoryForUserAsync(userId, isAdmin, isVet);
        var allUpcoming = await _vaccineService.GetUpcomingForUserAsync(userId, isAdmin, isVet);

        var matchingHistory = allHistory
            .Where(v => v.PetName.Equals(targetName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var matchingUpcoming = allUpcoming
            .Where(v => v.PetName.Equals(targetName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Hayvanın hiç aşısı yoksa ama kullanıcıya aitse yine de doğru mesaj döndür
        if (matchingHistory.Count == 0 && matchingUpcoming.Count == 0)
        {
            var userPets = await _petService.GetPetsForUserAsync(userId, isAdmin);
            var ownedPet = userPets.FirstOrDefault(p => p.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));
            if (ownedPet == null)
            {
                return new
                {
                    success = false,
                    error = $"'{targetName}' adında erişim yetkiniz olan bir evcil hayvan bulunamadı."
                };
            }

            return new
            {
                success = true,
                pet = new { ownedPet.Id, ownedPet.Name, ownedPet.Species },
                upcoming = Array.Empty<object>(),
                history = Array.Empty<object>(),
                message = $"'{ownedPet.Name}' için henüz kayıtlı aşı bulunmamaktadır."
            };
        }

        var petInfo = matchingHistory.FirstOrDefault() ?? matchingUpcoming.First();
        return new
        {
            success = true,
            pet = new { Id = petInfo.PetId, Name = petInfo.PetName, Species = petInfo.PetSpecies },
            upcoming = matchingUpcoming.Select(v => new
            {
                v.Id,
                v.VaccineName,
                dateGiven = v.DateGiven.ToString("yyyy-MM-dd"),
                nextDoseDate = v.NextDoseDate?.ToString("yyyy-MM-dd"),
                v.DaysUntilNextDose,
                v.Notes
            }),
            history = matchingHistory.Select(v => new
            {
                v.Id,
                v.VaccineName,
                dateGiven = v.DateGiven.ToString("yyyy-MM-dd"),
                nextDoseDate = v.NextDoseDate?.ToString("yyyy-MM-dd"),
                v.Notes
            })
        };
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet, veteriner, tarih ve saat için 'Bekliyor' (Pending) durumunda yeni bir randevu oluşturur.")]
    public async Task<object> CreateAppointmentAsync(
        [Description("Evcil hayvan ID")] int petId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Veteriner hekim ID")] int veterinerId,
        [Description("Randevu tarihi (yyyy-MM-dd)")] string tarih,
        [Description("Başlangıç saati (HH:mm, örn. 10:00)")] string saat)
    {
        if (petId <= 0 || hizmetId <= 0 || veterinerId <= 0)
            return new { success = false, error = "petId, hizmetId ve veterinerId sıfırdan büyük olmalıdır." };

        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            return new { success = false, error = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz." };

        if (!TimeOnly.TryParseExact(saat?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTime))
            return new { success = false, error = "Geçersiz saat formatı. Lütfen HH:mm (örn. 10:00) formatında giriniz." };

        var (userId, isAdmin, _) = GetCurrentUserContext();
        if (string.IsNullOrEmpty(userId))
            return new { success = false, error = "Kimlik doğrulaması gerekli." };

        var result = await _appointmentService.CreateAsync(
            new AppointmentCreateDto
            {
                PetId = petId,
                ServiceId = hizmetId,
                DoctorId = veterinerId,
                Date = parsedDate,
                StartTime = parsedTime
            },
            userId,
            isAdmin);

        if (!result.Succeeded)
        {
            return new
            {
                success = false,
                error = result.ErrorMessage ?? "Randevu oluşturulamadı."
            };
        }

        var created = await _appointmentService.GetByIdAsync(result.Data);
        return new
        {
            success = true,
            appointmentId = result.Data,
            status = AppointmentStatus.Pending.ToString(),
            message = result.SuccessMessage,
            details = created == null ? null : new
            {
                petName = created.Pet?.Name,
                serviceName = created.Service?.Name,
                doctorName = created.Doctor?.FullName,
                startTime = created.StartTime.ToString("yyyy-MM-dd HH:mm"),
                endTime = created.EndTime.ToString("yyyy-MM-dd HH:mm"),
                created.DurationMinutes,
                created.Price
            }
        };
    }

    private (string? UserId, bool IsAdmin, bool IsVeteriner) GetCurrentUserContext()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null || user.Identity?.IsAuthenticated != true)
            return (null, false, false);

        return (
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            user.IsInRole(Roles.Admin),
            user.IsInRole(Roles.Veteriner)
        );
    }
}
