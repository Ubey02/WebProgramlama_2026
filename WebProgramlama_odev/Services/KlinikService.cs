using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _db;

    public KlinikService(ApplicationDbContext db) => _db = db;

    public Task<List<Klinik>> ListeleAsync() =>
        _db.Klinikler
           .Include(k => k.CalismaSaatleri)
           .Include(k => k.Hizmetler)
           .Include(k => k.Veterinerler)
           .OrderBy(k => k.Ad)
           .AsSplitQuery()        // 3 Include tek sorguda satır sayısını katlar, ayrı sorgulara böl
           .ToListAsync();

    public Task<Klinik?> GetirAsync(int id) =>
        _db.Klinikler
           .Include(k => k.CalismaSaatleri)
           .FirstOrDefaultAsync(k => k.Id == id);

    public async Task<ServisSonucu<Klinik>> EkleAsync(Klinik klinik)
    {
        var hata = Dogrula(klinik);
        if (hata is not null)
            return ServisSonucu<Klinik>.Hata(hata);

        if (await _db.Klinikler.AnyAsync(k => k.Ad == klinik.Ad))
            return ServisSonucu<Klinik>.Hata($"'{klinik.Ad}' adında bir klinik zaten var.", HataTuru.Cakisma);

        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
        return ServisSonucu<Klinik>.Tamam(klinik, $"'{klinik.Ad}' eklendi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(Klinik klinik)
    {
        var mevcut = await _db.Klinikler.FindAsync(klinik.Id);
        if (mevcut is null)
            return ServisSonucu.Bulunamadi("Klinik bulunamadı.");

        var hata = Dogrula(klinik);
        if (hata is not null)
            return ServisSonucu.Hata(hata);

        if (await _db.Klinikler.AnyAsync(k => k.Ad == klinik.Ad && k.Id != klinik.Id))
            return ServisSonucu.Hata($"'{klinik.Ad}' adında bir klinik zaten var.", HataTuru.Cakisma);

        // Yalnızca izin verilen alanları kopyala (over-posting'e karşı ikinci kat koruma)
        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;

        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Klinik güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik is null)
            return ServisSonucu.Bulunamadi("Klinik bulunamadı.");

        // DbContext'te Restrict koymuştuk: veritabanı zaten izin vermez.
        // Burada önceden kontrol edip kullanıcıya anlaşılır bir mesaj veriyoruz.
        if (await _db.Veterinerler.AnyAsync(v => v.KlinikId == id))
            return ServisSonucu.Hata("Bu klinikte kayıtlı hekimler var, önce onları taşıyın veya silin.", HataTuru.Cakisma);

        if (await _db.Hizmetler.AnyAsync(h => h.KlinikId == id))
            return ServisSonucu.Hata("Bu kliniğe ait hizmetler var, önce onları silin.", HataTuru.Cakisma);

        _db.Klinikler.Remove(klinik);     // çalışma saatleri Cascade ile birlikte silinir
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"'{klinik.Ad}' silindi.");
    }

    public async Task<ServisSonucu> CalismaSaatleriniKaydetAsync(int klinikId, List<KlinikCalismaSaati> saatler)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == klinikId))
            return ServisSonucu.Bulunamadi("Klinik bulunamadı.");

        // Aynı gün iki kez girilmiş mi?
        if (saatler.GroupBy(s => s.Gun).Any(g => g.Count() > 1))
            return ServisSonucu.Hata("Her gün için yalnızca bir çalışma aralığı girilebilir.");

        foreach (var s in saatler)
        {
            if (s.Acilis >= s.Kapanis)
                return ServisSonucu.Hata($"{GunAdi(s.Gun)}: açılış saati kapanıştan önce olmalıdır.");
        }

        // Eskileri sil, yenileri ekle (ExecuteDelete: tek SQL DELETE komutu)
        await _db.KlinikCalismaSaatleri.Where(s => s.KlinikId == klinikId).ExecuteDeleteAsync();

        foreach (var s in saatler)
        {
            _db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
            {
                KlinikId = klinikId,
                Gun = s.Gun,
                Acilis = s.Acilis,
                Kapanis = s.Kapanis
            });
        }
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Çalışma saatleri kaydedildi.");
    }

    public Task<KlinikCalismaSaati?> CalismaSaatiGetirAsync(int klinikId, DayOfWeek gun) =>
        _db.KlinikCalismaSaatleri.FirstOrDefaultAsync(s => s.KlinikId == klinikId && s.Gun == gun);

    // --- yardımcılar ---

    private static string? Dogrula(Klinik k)
    {
        k.Ad = (k.Ad ?? "").Trim();
        k.Adres = (k.Adres ?? "").Trim();
        k.Telefon = (k.Telefon ?? "").Trim();

        if (k.Ad.Length < 2) return "Klinik adı en az 2 karakter olmalıdır.";
        if (k.Adres.Length < 5) return "Adres en az 5 karakter olmalıdır.";
        if (k.Telefon.Length < 7) return "Geçerli bir telefon numarası girin.";
        return null;   // null = hata yok
    }

    // DayOfWeek İngilizce (Monday...), ekranda Türkçe gösterelim
    public static string GunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };
}