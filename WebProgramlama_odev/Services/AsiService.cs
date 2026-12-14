using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class AsiService : IAsiService
{
    private readonly ApplicationDbContext _db;
    private readonly IEvcilHayvanService _hayvanService;   // erişim kontrolünü tekrar yazmıyoruz

    public AsiService(ApplicationDbContext db, IEvcilHayvanService hayvanService)
    {
        _db = db;
        _hayvanService = hayvanService;
    }

    public async Task<ServisSonucu<AsiTakvimi>> TakvimAsync(int hayvanId, IslemYapan kim)
    {
        var hayvan = await _hayvanService.GetirAsync(hayvanId, kim);   // erişim kontrolü içinde
        if (hayvan is null)
            return ServisSonucu<AsiTakvimi>.Bulunamadi("Evcil hayvan bulunamadı.");

        var bugun = DateTime.Today;
        var asilar = hayvan.AsiKayitlari;

        var takvim = new AsiTakvimi(
            Hayvan: hayvan,
            Gecmis: asilar.OrderByDescending(a => a.YapildigiTarih).ToList(),
            Yaklasan: asilar.Where(a => a.SonrakiDozTarihi >= bugun)
                            .OrderBy(a => a.SonrakiDozTarihi).ToList(),
            Geciken: asilar.Where(a => a.SonrakiDozTarihi < bugun)
                           .OrderBy(a => a.SonrakiDozTarihi).ToList());

        return ServisSonucu<AsiTakvimi>.Tamam(takvim);
    }

    public async Task<AsiKaydi?> GetirAsync(int id, IslemYapan kim)
    {
        var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi is null || !await _hayvanService.ErisimVarMiAsync(asi.EvcilHayvanId, kim))
            return null;
        return asi;
    }

    // Aşı kaydını yalnızca veteriner (randevusu olan hayvana) veya admin girer/değiştirir.
    // Sahip aşıları yalnızca görür: tıbbi kaydı sahibinin değiştirmesi mantıklı değil.
    private static bool YazabilirMi(IslemYapan kim) => kim.Admin || kim.Veteriner;
    private const string YetkiMesaji = "Aşı kayıtlarını yalnızca veteriner hekim girebilir.";

    public async Task<ServisSonucu<AsiKaydi>> EkleAsync(AsiKaydi asi, IslemYapan kim)
    {
        if (!YazabilirMi(kim))
            return ServisSonucu<AsiKaydi>.Hata(YetkiMesaji, HataTuru.Yetkisiz);

        if (!await _hayvanService.ErisimVarMiAsync(asi.EvcilHayvanId, kim))
            return ServisSonucu<AsiKaydi>.Bulunamadi("Evcil hayvan bulunamadı.");

        var hata = Dogrula(asi);
        if (hata is not null)
            return ServisSonucu<AsiKaydi>.Hata(hata);

        asi.Id = 0;
        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
        return ServisSonucu<AsiKaydi>.Tamam(asi, $"'{asi.AsiAdi}' aşısı kaydedildi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(AsiKaydi asi, IslemYapan kim)
    {
        if (!YazabilirMi(kim))
            return ServisSonucu.Hata(YetkiMesaji, HataTuru.Yetkisiz);

        var mevcut = await _db.AsiKayitlari.FindAsync(asi.Id);
        if (mevcut is null || !await _hayvanService.ErisimVarMiAsync(mevcut.EvcilHayvanId, kim))
            return ServisSonucu.Bulunamadi("Aşı kaydı bulunamadı.");

        var hata = Dogrula(asi);
        if (hata is not null)
            return ServisSonucu.Hata(hata);

        mevcut.AsiAdi = asi.AsiAdi;
        mevcut.YapildigiTarih = asi.YapildigiTarih;
        mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;
        mevcut.Notlar = asi.Notlar;
        // EvcilHayvanId kopyalanmıyor: kayıt başka bir hayvana taşınamaz

        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Aşı kaydı güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id, IslemYapan kim)
    {
        if (!YazabilirMi(kim))
            return ServisSonucu.Hata(YetkiMesaji, HataTuru.Yetkisiz);

        var asi = await _db.AsiKayitlari.FindAsync(id);
        if (asi is null || !await _hayvanService.ErisimVarMiAsync(asi.EvcilHayvanId, kim))
            return ServisSonucu.Bulunamadi("Aşı kaydı bulunamadı.");

        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"'{asi.AsiAdi}' kaydı silindi.");
    }

    private static string? Dogrula(AsiKaydi a)
    {
        a.AsiAdi = (a.AsiAdi ?? "").Trim();
        a.Notlar = string.IsNullOrWhiteSpace(a.Notlar) ? null : a.Notlar.Trim();

        if (a.AsiAdi.Length < 2) return "Aşı adı en az 2 karakter olmalıdır.";
        if (a.YapildigiTarih.Date > DateTime.Today) return "Yapıldığı tarih ileri bir tarih olamaz.";
        if (a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date <= a.YapildigiTarih.Date)
            return "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.";
        return null;
    }
}