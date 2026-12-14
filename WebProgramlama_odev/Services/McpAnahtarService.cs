using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

/// <summary>
/// MCP anahtarı: yapay zekâ programının "ben şu üye adına geldim" diye gösterdiği kart.
/// Anahtarın KENDİSİ değil, PARMAK İZİ (SHA-256 hash) saklanır:
/// veritabanı ele geçse bile anahtarlar okunamaz (şifrelerde olduğu gibi).
/// Yer: Identity'nin AspNetUserTokens tablosu → yeni tablo / migration gerekmez.
/// </summary>
public class McpAnahtarService : IMcpAnahtarService
{
    private const string Saglayici = "MCP";      // tablodaki LoginProvider sütunu
    private const string Ad = "Anahtar";         // tablodaki Name sütunu

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public McpAnahtarService(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<string> UretAsync(string kullaniciId)
    {
        var kullanici = await _userManager.FindByIdAsync(kullaniciId)
                        ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        // 32 rastgele bayt → tahmin edilemez anahtar: "svk_" + 64 karakter
        var anahtar = "svk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        // Kullanıcı başına TEK anahtar: yenisi eskisinin üzerine yazılır
        await _userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, Ad, ParmakIzi(anahtar));

        return anahtar;   // anahtarın kendisi sadece BU AN üyeye gösterilir
    }

    public Task<bool> VarMiAsync(string kullaniciId) =>
        _db.UserTokens.AnyAsync(t => t.UserId == kullaniciId && t.LoginProvider == Saglayici && t.Name == Ad);

    public async Task SilAsync(string kullaniciId)
    {
        var kullanici = await _userManager.FindByIdAsync(kullaniciId);
        if (kullanici is not null)
            await _userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, Ad);
    }

    public async Task<string?> SahibiniBulAsync(string anahtar)
    {
        if (string.IsNullOrWhiteSpace(anahtar) || !anahtar.StartsWith("svk_"))
            return null;

        // Gelen anahtarın parmak izini al, tabloda aynı iz var mı bak
        var iz = ParmakIzi(anahtar);
        return await _db.UserTokens
            .Where(t => t.LoginProvider == Saglayici && t.Name == Ad && t.Value == iz)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();
    }

    // SHA-256: aynı girdi → hep aynı iz; izden anahtar geri ÇIKARILAMAZ
    private static string ParmakIzi(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}