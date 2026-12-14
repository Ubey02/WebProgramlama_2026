using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class HizmetService : IHizmetService
{
    private readonly ApplicationDbContext _db;

    public HizmetService(ApplicationDbContext db) => _db = db;

    public Task<List<Hizmet>> ListeleAsync(int? klinikId = null)
    {
        // IQueryable: sorgu henüz çalışmadı, parça parça kuruluyor (Hafta 11 LINQ)
        var sorgu = _db.Hizmetler.Include(h => h.Klinik).AsQueryable();

        if (klinikId.HasValue)
            sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);

        return sorgu.OrderBy(h => h.Ad).ToListAsync();   // SQL burada çalışır
    }

    public Task<Hizmet?> GetirAsync(int id) =>
        _db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);

    public async Task<ServisSonucu<Hizmet>> EkleAsync(Hizmet hizmet)
    {
        var hata = await DogrulaAsync(hizmet);
        if (hata is not null)
            return ServisSonucu<Hizmet>.Hata(hata.Value.mesaj, hata.Value.tur);

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        return ServisSonucu<Hizmet>.Tamam(hizmet, $"'{hizmet.Ad}' eklendi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await _db.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut is null)
            return ServisSonucu.Bulunamadi("Hizmet bulunamadı.");

        var hata = await DogrulaAsync(hizmet);
        if (hata is not null)
            return ServisSonucu.Hata(hata.Value.mesaj, hata.Value.tur);

        mevcut.KlinikId = hizmet.KlinikId;
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        // Not: eski randevuların ücret/süresi DEĞİŞMEZ, çünkü randevuda kopyaları var (Adım 2'deki karar)

        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Hizmet güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return ServisSonucu.Bulunamadi("Hizmet bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            return ServisSonucu.Hata(
                "Bu hizmete ait randevular var; geçmiş kayıtlar ve ciro raporu bozulmasın diye silinemez.",
                HataTuru.Cakisma);

        _db.Hizmetler.Remove(hizmet);     // hekim-hizmet bağlantıları Cascade ile silinir
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"'{hizmet.Ad}' silindi.");
    }

    // Hata varsa (mesaj, tür) döner, yoksa null
    private async Task<(string mesaj, HataTuru tur)?> DogrulaAsync(Hizmet h)
    {
        h.Ad = (h.Ad ?? "").Trim();
        h.Aciklama = string.IsNullOrWhiteSpace(h.Aciklama) ? null : h.Aciklama.Trim();

        if (h.Ad.Length < 2) return ("Hizmet adı en az 2 karakter olmalıdır.", HataTuru.Gecersiz);
        if (h.SureDakika is < 5 or > 480) return ("Süre 5 ile 480 dakika arasında olmalıdır.", HataTuru.Gecersiz);
        if (h.Ucret < 0) return ("Ücret negatif olamaz.", HataTuru.Gecersiz);

        if (!await _db.Klinikler.AnyAsync(k => k.Id == h.KlinikId))
            return ("Seçilen klinik bulunamadı.", HataTuru.Gecersiz);

        if (await _db.Hizmetler.AnyAsync(x => x.KlinikId == h.KlinikId && x.Ad == h.Ad && x.Id != h.Id))
            return ($"Bu klinikte '{h.Ad}' adında bir hizmet zaten var.", HataTuru.Cakisma);

        return null;
    }
}