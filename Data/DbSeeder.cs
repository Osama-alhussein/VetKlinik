using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var config = sp.GetRequiredService<IConfiguration>();
        var env = sp.GetRequiredService<IHostEnvironment>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        // Bekleyen migration'ları uygular (veritabanı yoksa oluşturur)
        await db.Database.MigrateAsync();

        // 1) Roller
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2) Admin hesabı (yapılandırılabilir öğrenci numarası + güvenli parola kaynağı)
        var studentNumber = config["SeedAdmin:StudentNumber"];
        var emailDomain = config["SeedAdmin:EmailDomain"] ?? "sakarya.edu.tr";
        var adminEmail = !string.IsNullOrWhiteSpace(config["SeedAdmin:Email"])
            ? config["SeedAdmin:Email"]!
            : $"{(string.IsNullOrWhiteSpace(studentNumber) ? "ogrencinumarasi" : studentNumber.Trim())}@{emailDomain}";
        var adminPassword = config["SeedAdmin:Password"];

        await EnsureUserAsync(userManager, adminEmail, adminPassword, "Sistem Yöneticisi", Roles.Admin, logger);

        // 3) Demo veriler (yalnızca Development ortamında ve veritabanı boşsa)
        if (!env.IsDevelopment() || await db.Clinics.AnyAsync()) return;

        var clinic = new Clinic
        {
            Name = "Pati Veteriner Kliniği",
            Address = "Serdivan / Sakarya",
            Phone = "0264 000 00 00",
            OpenTime = new TimeOnly(9, 0),
            CloseTime = new TimeOnly(18, 0)
        };
        db.Clinics.Add(clinic);

        var specialties = new[]
        {
            new Specialty { Name = "Küçük Hayvan" },
            new Specialty { Name = "Egzotik Hayvan" },
            new Specialty { Name = "Cerrahi" },
            new Specialty { Name = "Dermatoloji" }
        };
        db.Specialties.AddRange(specialties);

        var serviceList = new List<Service>
        {
            new() { Clinic = clinic, Name = "Muayene",        Description = "Genel sağlık muayenesi",      DurationMinutes = 30, Price = 500m },
            new() { Clinic = clinic, Name = "Aşı",            Description = "Rutin aşı uygulaması",        DurationMinutes = 20, Price = 350m },
            new() { Clinic = clinic, Name = "Kısırlaştırma",  Description = "Ameliyat ve takip",           DurationMinutes = 90, Price = 3500m },
            new() { Clinic = clinic, Name = "Diş Temizliği",  Description = "Diş taşı temizliği",          DurationMinutes = 60, Price = 1800m },
            new() { Clinic = clinic, Name = "Tıraş ve Bakım", Description = "Tıraş, tırnak, kulak bakımı", DurationMinutes = 45, Price = 600m }
        };
        db.Services.AddRange(serviceList);
        await db.SaveChangesAsync();

        // 4) Demo veteriner (parola User Secrets / yerel yapılandırmadan okunur)
        var vetUser = await EnsureUserAsync(
            userManager, "veteriner@vet.local", config["SeedDemo:VetPassword"],
            "Dr. Ayşe Yılmaz", Roles.Veteriner, logger);

        if (vetUser != null)
        {
            var doctor = new Doctor
            {
                ClinicId = clinic.Id,
                UserId = vetUser.Id,
                FullName = vetUser.FullName,
                Specialties = specialties.Take(2).ToList(),
                Services = serviceList
            };
            var weekdays = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday
            };
            foreach (var day in weekdays)
            {
                doctor.Availabilities.Add(new DoctorAvailability { Day = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(12, 0) });
                doctor.Availabilities.Add(new DoctorAvailability { Day = day, StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(17, 0) });
            }
            db.Doctors.Add(doctor);
        }

        // 5) Demo üye + evcil hayvan + aşılar
        var member = await EnsureUserAsync(
            userManager, "uye@vet.local", config["SeedDemo:MemberPassword"],
            "Mehmet Demir", Roles.Uye, logger);

        if (member != null)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var pet = new Pet
            {
                OwnerId = member.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "British Shorthair",
                BirthDate = today.AddYears(-3),
                WeightKg = 4.2m
            };
            pet.VaccineRecords.Add(new VaccineRecord { VaccineName = "Karma Aşı", DateGiven = today.AddDays(-340), NextDoseDate = today.AddDays(25) });
            pet.VaccineRecords.Add(new VaccineRecord { VaccineName = "Kuduz Aşısı", DateGiven = today.AddMonths(-6), NextDoseDate = today.AddMonths(6) });
            db.Pets.Add(pet);
        }

        await db.SaveChangesAsync();
    }

    private static async Task<AppUser?> EnsureUserAsync(
        UserManager<AppUser> userManager,
        string email,
        string? password,
        string fullName,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null)
        {
            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);
            return user;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "'{Email}' kullanıcısı için parola yapılandırılmadığından otomatik oluşturulmadı. " +
                "Geliştirme ortamında 'dotnet user-secrets' veya ortam değişkeni kullanın.",
                email);
            return null;
        }

        user = new AppUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Kullanıcı oluşturulamadı: " + string.Join("; ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
