using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    private readonly ApplicationDbContext _db;

    public EvcilHayvanService(ApplicationDbContext db) => _db = db;

    public Task<List<EvcilHayvan>> HayvanlarimAsync(string sahipId) =>
        _db.EvcilHayvanlar
           .Where(h => h.SahipId == sahipId)          // ← IDOR koruması: YALNIZCA kendi hayvanları
           .Include(h => h.AsiKayitlari)
           .OrderBy(h => h.Ad)
           .ToListAsync();

    public Task<List<EvcilHayvan>> HekiminHastalariAsync(string hekimKullaniciId, string? ara = null)
    {
        var sorgu = _db.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)   // "son randevu" hekime göre süzülür
            // IDOR koruması: yalnızca BU hekimde randevusu olan hayvanlar
            .Where(h => h.Randevular.Any(r => r.Veteriner!.KullaniciId == hekimKullaniciId));

        if (!string.IsNullOrWhiteSpace(ara))
        {
            ara = ara.Trim();
            sorgu = sorgu.Where(h => h.Ad.Contains(ara) || h.Sahip!.AdSoyad.Contains(ara));
        }

        return sorgu.OrderBy(h => h.Ad).AsSplitQuery().ToListAsync();
    }

    public async Task<EvcilHayvan?> GetirAsync(int id, IslemYapan kim)
    {
        if (!await ErisimVarMiAsync(id, kim))
            return null;

        return await _db.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<ServisSonucu<EvcilHayvan>> EkleAsync(EvcilHayvan hayvan, string sahipId)
    {
        var hata = Dogrula(hayvan);
        if (hata is not null)
            return ServisSonucu<EvcilHayvan>.Hata(hata);

        // Sahibi formdan/istekten DEĞİL, giriş yapan kullanıcıdan alıyoruz.
        // Böylece kimse başkası adına hayvan ekleyemez (over-posting koruması).
        hayvan.SahipId = sahipId;
        hayvan.Id = 0;

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return ServisSonucu<EvcilHayvan>.Tamam(hayvan, $"{hayvan.Ad} kaydedildi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(EvcilHayvan hayvan, IslemYapan kim)
    {
        var mevcut = await _db.EvcilHayvanlar.FindAsync(hayvan.Id);

        // Düzenleme yalnızca SAHİBİ veya ADMIN tarafından yapılabilir
        if (mevcut is null || (!kim.Admin && mevcut.SahipId != kim.KullaniciId))
            return ServisSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        var hata = Dogrula(hayvan);
        if (hata is not null)
            return ServisSonucu.Hata(hata);

        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;
        if (hayvan.FotografYolu is not null)        // yeni fotoğraf yüklendiyse değiştir
            mevcut.FotografYolu = hayvan.FotografYolu;
        // SahipId bilerek kopyalanmıyor: sahip değiştirilemez

        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"{mevcut.Ad} güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id, IslemYapan kim)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null || (!kim.Admin && hayvan.SahipId != kim.KullaniciId))
            return ServisSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return ServisSonucu.Hata(
                $"{hayvan.Ad} adına randevu kayıtları var; muayene geçmişi korunmak için silinemez.",
                HataTuru.Cakisma);

        _db.EvcilHayvanlar.Remove(hayvan);   // aşı kayıtları Cascade ile silinir
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"{hayvan.Ad} silindi.");
    }

    public async Task<bool> ErisimVarMiAsync(int hayvanId, IslemYapan kim)
    {
        // Admin: hayvan varsa görür
        if (kim.Admin)
            return await _db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId);

        // Sahibi
        if (await _db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == kim.KullaniciId))
            return true;

        // Veteriner: yalnızca KENDİSİNDE randevusu olan hayvanlar
        if (kim.Veteriner)
            return await _db.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvanId && r.Veteriner!.KullaniciId == kim.KullaniciId);

        return false;
    }

    private static string? Dogrula(EvcilHayvan h)
    {
        h.Ad = (h.Ad ?? "").Trim();
        h.Irk = string.IsNullOrWhiteSpace(h.Irk) ? null : h.Irk.Trim();

        if (h.Ad.Length < 2) return "Hayvanın adı en az 2 karakter olmalıdır.";
        if (!Enum.IsDefined(h.Tur)) return "Geçersiz tür.";
        if (h.DogumTarihi.Date > DateTime.Today) return "Doğum tarihi ileri bir tarih olamaz.";
        if (h.DogumTarihi.Date < DateTime.Today.AddYears(-50)) return "Doğum tarihi çok eski görünüyor.";
        if (h.Kilo is <= 0 or > 200) return "Kilo 0 ile 200 kg arasında olmalıdır.";
        return null;
    }
}