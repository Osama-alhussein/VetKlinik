using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Authentication;

/// <summary>
/// MCP istemcilerinin (MCP Inspector, VS Code vb.) ASP.NET Core Identity kullanıcılarıyla
/// HTTP Basic Authorization üzerinden kimlik doğrulaması yapmasını sağlar.
/// </summary>
public class McpBasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBasic";

    private readonly UserManager<AppUser> _userManager;

    public McpBasicAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<AppUser> userManager)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
            return AuthenticateResult.NoResult();

        if (!AuthenticationHeaderValue.TryParse(headerValues.FirstOrDefault(), out var authHeader) ||
            !string.Equals(authHeader.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(authHeader.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        string decoded;
        try
        {
            var bytes = Convert.FromBase64String(authHeader.Parameter);
            decoded = Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException)
        {
            return AuthenticateResult.Fail("Geçersiz Basic Authorization başlığı.");
        }

        var sepIndex = decoded.IndexOf(':');
        if (sepIndex <= 0)
            return AuthenticateResult.Fail("E-posta ve şifre formatı geçersiz.");

        var email = decoded[..sepIndex].Trim();
        var password = decoded[(sepIndex + 1)..];

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, password))
            return AuthenticateResult.Fail("Geçersiz kullanıcı adı veya şifre.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("FullName", user.FullName)
        };

        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Basic realm=\"VetKlinik MCP\"";
        return base.HandleChallengeAsync(properties);
    }
}
