using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Mcp;

/// <summary>
/// "McpAnahtari" kimlik doğrulama şeması.
/// İstekte  Authorization: Bearer svk_...  başlığı varsa anahtarın sahibini bulur
/// ve isteği O ÜYE giriş yapmış gibi işaretler (User = o üye).
/// Böylece araçlar, MVC'deki gibi User.KullaniciId() ile "kim?" sorusunu cevaplar.
/// </summary>
public class McpAnahtarDogrulama : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Sema = "McpAnahtari";   // şemanın adı (Program.cs'te kullanılır)

    private readonly IMcpAnahtarService _anahtarService;
    private readonly UserManager<ApplicationUser> _userManager;

    // İlk üç parametre ASP.NET'in temel sınıfı (base) için zorunlu; son ikisi bizim servislerimiz
    public McpAnahtarDogrulama(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpAnahtarService anahtarService,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _anahtarService = anahtarService;
        _userManager = userManager;
    }

    // Her istekte çalışır: "Bu istek kimden geliyor?"
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // 1) Başlığı oku: "Bearer svk_3f9a..."
        string? baslik = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();          // anahtar hiç gönderilmemiş

        var anahtar = baslik["Bearer ".Length..].Trim();   // "Bearer " kısmını at, anahtarı al

        // 2) Anahtar kimin? (servis parmak izini alıp tabloda arar)
        var kullaniciId = await _anahtarService.SahibiniBulAsync(anahtar);
        if (kullaniciId is null)
            return AuthenticateResult.Fail("Geçersiz anahtar.");

        var kullanici = await _userManager.FindByIdAsync(kullaniciId);
        if (kullanici is null)
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

        // 3) Kimlik kartını (claims) hazırla: Id, ad ve ROLLER
        var bilgiler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),      // User.KullaniciId() bunu okur
            new(ClaimTypes.Name, kullanici.UserName ?? "")
        };
        foreach (var rol in await _userManager.GetRolesAsync(kullanici))
            bilgiler.Add(new(ClaimTypes.Role, rol));          // [Authorize(Roles=...)] bunu okur

        // 4) "Bu istek bu kullanıcıdan" diye işaretle
        var kimlik = new ClaimsIdentity(bilgiler, Sema);
        var bilet = new AuthenticationTicket(new ClaimsPrincipal(kimlik), Sema);
        return AuthenticateResult.Success(bilet);
    }

    // Kimlik yoksa / geçersizse: giriş sayfasına YÖNLENDİRME YOK, sadece 401
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";   // "Bana Bearer anahtar göster" ipucu
        return Task.CompletedTask;
    }
}