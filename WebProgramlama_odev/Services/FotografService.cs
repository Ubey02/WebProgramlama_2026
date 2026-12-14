using Microsoft.AspNetCore.Http;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class FotografService : IFotografService
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long EnFazlaBoyut = 2 * 1024 * 1024;   // 2 MB

    // IWebHostEnvironment: uygulamanın klasör bilgisi (wwwroot'un diskteki yeri)
    private readonly IWebHostEnvironment _ortam;

    public FotografService(IWebHostEnvironment ortam) => _ortam = ortam;

    public async Task<ServisSonucu<string>> KaydetAsync(IFormFile dosya, string klasor)
    {
        if (dosya is null || dosya.Length == 0)
            return ServisSonucu<string>.Hata("Dosya seçilmedi.");

        if (dosya.Length > EnFazlaBoyut)
            return ServisSonucu<string>.Hata("Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti) || !dosya.ContentType.StartsWith("image/"))
            return ServisSonucu<string>.Hata("Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.");

        // Uzantı ve ContentType'ı tarayıcı gönderir, değiştirilebilir. Dosyanın ilk baytlarına
        // (imzasına) bakarak gerçekten resim olduğunu doğruluyoruz.
        if (!await ResimMiAsync(dosya))
            return ServisSonucu<string>.Hata("Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.");

        var hedefKlasor = Path.Combine(_ortam.WebRootPath, "uploads", klasor);
        Directory.CreateDirectory(hedefKlasor);   // klasör yoksa oluşturur, varsa bir şey yapmaz

        // Kullanıcının verdiği dosya adını kullanmıyoruz (../../ gibi tehlikeli adlar olabilir).
        // Rastgele, benzersiz bir ad veriyoruz: Guid = dünyada tekrar etmeyen kimlik.
        var yeniAd = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(hedefKlasor, yeniAd);

        await using (var akis = new FileStream(tamYol, FileMode.Create))
        {
            await dosya.CopyToAsync(akis);
        }

        return ServisSonucu<string>.Tamam($"/uploads/{klasor}/{yeniAd}");
    }

    public void Sil(string? webYolu)
    {
        // Yalnızca kendi yüklediğimiz klasördeki dosyaları silebilsin
        if (string.IsNullOrWhiteSpace(webYolu) || !webYolu.StartsWith("/uploads/"))
            return;

        var uploads = Path.GetFullPath(Path.Combine(_ortam.WebRootPath, "uploads")) + Path.DirectorySeparatorChar;
        var tamYol = Path.GetFullPath(Path.Combine(_ortam.WebRootPath,
            webYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));

        // "/uploads/../appsettings.json" gibi yollar uploads klasörünün dışına çıkamasın
        if (!tamYol.StartsWith(uploads, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(tamYol))
            File.Delete(tamYol);
    }

    // JPG: FF D8 FF · PNG: 89 50 4E 47 · WEBP: "RIFF" .... "WEBP"
    private static async Task<bool> ResimMiAsync(IFormFile dosya)
    {
        var b = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAtLeastAsync(b, b.Length, throwOnEndOfStream: false);
        if (okunan < 12) return false;

        bool jpg = b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
        bool png = b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
        bool webp = b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                    && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';
        return jpg || png || webp;
    }
}