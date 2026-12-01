using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VetKlinik.Mcp;

// MCP istemcileri "Authorization: Bearer <token>" başlığıyla bağlanır.
// Token, kullanıcı Profil sayfasında üretir; veritabanında yalnızca SHA-256 özeti saklanır.
public class McpTokenHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "McpToken";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;

    public McpTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, ApplicationDbContext db, UserManager<ApplicationUser> um)
        : base(options, logger, encoder)
    {
        _db = db;
        _um = um;
    }

    public static string Ozet(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = baslik["Bearer ".Length..].Trim();
        if (token.Length < 20) return AuthenticateResult.Fail("Geçersiz token.");

        var ozet = Ozet(token);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.McpTokenHash == ozet);
        if (user == null) return AuthenticateResult.Fail("Geçersiz token.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id)
        };
        foreach (var rol in await _um.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
