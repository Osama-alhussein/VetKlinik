using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Mcp;

/// <summary>MCP sunucusu temel bağlantı ve servis katmanı doğrulama aracı.</summary>
[McpServerToolType]
public class VetKlinikSetupTools
{
    private readonly IClinicService _clinicService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetKlinikSetupTools(IClinicService clinicService, IHttpContextAccessor httpContextAccessor)
    {
        _clinicService = clinicService;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "klinik_bilgisi"), Description("Klinik bilgilerini, çalışma saatlerini ve oturum açmış kullanıcı bilgisini döndürür.")]
    public async Task<object> GetClinicInfoAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var email = user?.FindFirstValue(ClaimTypes.Email) ?? user?.Identity?.Name ?? "unknown";
        var roles = user?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? [];

        var clinics = await _clinicService.GetAllAsync();
        return new
        {
            authenticatedUser = email,
            roles,
            clinics = clinics.Select(c => new
            {
                c.Id,
                c.Name,
                c.Address,
                c.Phone,
                openTime = c.OpenTime.ToString("HH:mm"),
                closeTime = c.CloseTime.ToString("HH:mm")
            })
        };
    }
}
