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

        var hedefKlasor = Path.Combine(_ortam.WebRootPath, "uploads", klasor);
        Directory.CreateDirectory(hedefKlasor);   // klasör yoksa oluşturur, varsa bir şey yapmaz

        // Kullanıcının verdiği dosya adını KULLANMIYORUZ (../../ gibi tehlikeli adlar olabilir).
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

        var tamYol = Path.Combine(_ortam.WebRootPath,
            webYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        if (File.Exists(tamYol))
            File.Delete(tamYol);
    }
}