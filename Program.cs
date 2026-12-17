using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Authentication;
using VetKlinik.Authorization;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Implementations;
using VetKlinik.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Yerel gizli ayarlar (.gitignore içinde yer alır; depoya eklenmez)
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Veritabanı (SQLite). Başka bir sağlayıcıya geçmek için yalnızca bu satır değişir.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity (roller dahil). Ödev admin şifresi "sau" olduğu için parola kuralları gevşetildi.
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;

    // REST API ve MCP isteklerinde HTML yönlendirmesi (302) yerine uygun 401/403 durum kodlarını döndür
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBasicAuthenticationHandler>(
        McpBasicAuthenticationHandler.SchemeName, _ => { });

// Rol tabanlı ve kaynak sahipliği (IDOR koruması) yetkilendirme politikaları
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
    options.AddPolicy(Policies.VeterinerOnly, policy => policy.RequireRole(Roles.Veteriner));
    options.AddPolicy(Policies.UyeOnly, policy => policy.RequireRole(Roles.Uye));
    options.AddPolicy(Policies.VeterinerOrAdmin, policy => policy.RequireRole(Roles.Veteriner, Roles.Admin));
    options.AddPolicy(Policies.AuthenticatedUser, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Policies.McpAccess, policy =>
    {
        policy.AddAuthenticationSchemes(
            IdentityConstants.ApplicationScheme,
            McpBasicAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddSingleton<IAuthorizationHandler, PetAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, AppointmentAuthorizationHandler>();

// Paylaşılan servis katmanı (MVC, REST API ve MCP araçları için tek iş mantığı kaynağı)
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IVeterinaryServiceCatalog, VeterinaryServiceCatalog>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccineService, VaccineService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddSingleton<LocalPhotoStorage>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews();

// Resmi MCP (Model Context Protocol) sunucusu
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithToolsFromAssembly();

var app = builder.Build();

// Roller, admin ve demo verileri
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Önce "kimsin?"
app.UseAuthorization();  // Sonra "yetkin var mı?"

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp")
    .RequireAuthorization(Policies.McpAccess);

app.Run();
