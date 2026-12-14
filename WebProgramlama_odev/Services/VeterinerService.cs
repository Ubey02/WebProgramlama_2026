using WebProgramlama_odev.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Ortak Include zinciri: hekimi gösterirken hep bunlar lazım
    private IQueryable<Veteriner> TamSorgu() =>
        _db.Veterinerler
           .Include(v => v.Kullanici)
           .Include(v => v.Klinik)
           .Include(v => v.Uzmanliklar).ThenInclude(vu => vu.UzmanlikAlani)
           .Include(v => v.Hizmetler).ThenInclude(vh => vh.Hizmet)
           .Include(v => v.Musaitlikler)
           .AsSplitQuery();

    public Task<List<Veteriner>> ListeleAsync(int? uzmanlikId = null, int? hizmetId = null, int? klinikId = null)
    {
        var sorgu = TamSorgu();

        // Her filtre yalnızca değer verildiyse eklenir (LINQ sorgusu parça parça kurulur)
        if (uzmanlikId.HasValue)
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.UzmanlikAlaniId == uzmanlikId.Value));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId.Value));
        if (klinikId.HasValue)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

        return sorgu.OrderBy(v => v.Kullanici!.AdSoyad).ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id) =>
        TamSorgu().FirstOrDefaultAsync(v => v.Id == id);

    public Task<Veteriner?> KullaniciIdIleGetirAsync(string kullaniciId) =>
        TamSorgu().FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

    public async Task<ServisSonucu<Veteriner>> OlusturAsync(VeterinerBilgisi b)
    {
        var hata = await DogrulaAsync(b);
        if (hata is not null)
            return ServisSonucu<Veteriner>.Hata(hata);

        if (string.IsNullOrWhiteSpace(b.Sifre) || b.Sifre.Length < 3)
            return ServisSonucu<Veteriner>.Hata("Şifre en az 3 karakter olmalıdır.");

        if (await _userManager.FindByEmailAsync(b.Email) is not null)
            return ServisSonucu<Veteriner>.Hata("Bu e-posta adresi zaten kayıtlı.", HataTuru.Cakisma);

        // TRANSACTION: hesap + hekim kaydı birlikte. Hata olursa ikisi de geri alınır.
        await using var islem = await _db.Database.BeginTransactionAsync();

        var kullanici = new ApplicationUser
        {
            UserName = b.Email,
            Email = b.Email,
            EmailConfirmed = true,
            AdSoyad = b.AdSoyad
        };
        var sonuc = await _userManager.CreateAsync(kullanici, b.Sifre);
        if (!sonuc.Succeeded)
            return ServisSonucu<Veteriner>.Hata(string.Join(" ", sonuc.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(kullanici, SeedData.RolVeteriner);

        var hekim = new Veteriner
        {
            KullaniciId = kullanici.Id,
            KlinikId = b.KlinikId,
            Unvan = b.Unvan,
            Biyografi = b.Biyografi,
            Uzmanliklar = b.UzmanlikIdleri.Distinct()
                .Select(id => new VeterinerUzmanlik { UzmanlikAlaniId = id }).ToList(),
            Hizmetler = b.HizmetIdleri.Distinct()
                .Select(id => new VeterinerHizmet { HizmetId = id }).ToList()
        };
        _db.Veterinerler.Add(hekim);
        await _db.SaveChangesAsync();

        await islem.CommitAsync();   // buraya kadar her şey yolundaysa kalıcı yap
        return ServisSonucu<Veteriner>.Tamam(hekim, $"{b.AdSoyad} eklendi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(int id, VeterinerBilgisi b)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim is null)
            return ServisSonucu.Bulunamadi("Hekim bulunamadı.");

        var hata = await DogrulaAsync(b);
        if (hata is not null)
            return ServisSonucu.Hata(hata);

        var kullanici = hekim.Kullanici!;
        if (!string.Equals(kullanici.Email, b.Email, StringComparison.OrdinalIgnoreCase))
        {
            if (await _userManager.FindByEmailAsync(b.Email) is not null)
                return ServisSonucu.Hata("Bu e-posta adresi başka bir hesapta kayıtlı.", HataTuru.Cakisma);
            kullanici.Email = b.Email;
            kullanici.UserName = b.Email;
            kullanici.NormalizedEmail = _userManager.NormalizeEmail(b.Email);
            kullanici.NormalizedUserName = _userManager.NormalizeName(b.Email);
        }
        kullanici.AdSoyad = b.AdSoyad;

        // Kurgu: ileri tarihli aktif randevusu varken hekim başka kliniğe taşınamaz
        // (hayvan sahibi eski klinikte bekler, randevu yeni klinikte görünür)
        if (hekim.KlinikId != b.KlinikId)
        {
            var simdi = DateTime.Now;
            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id && r.BaslangicZamani > simdi
                    && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)))
                return ServisSonucu.Hata("Hekimin ileri tarihli randevuları var; önce onları sonuçlandırın, sonra kliniğini değiştirin.");

            // Eski kliniğin saatlerine göre girilmiş müsaitlikler yeni klinikte geçersiz olabilir: sıfırla
            await _db.VeterinerMusaitlikleri.Where(m => m.VeterinerId == id).ExecuteDeleteAsync();
        }

        hekim.KlinikId = b.KlinikId;
        hekim.Unvan = b.Unvan;
        hekim.Biyografi = b.Biyografi;

        // Çoka-çok listeleri FARK alarak güncelle: çıkarılanı sil, yeni olanı ekle
        var yeniUzmanliklar = b.UzmanlikIdleri.Distinct().ToList();
        hekim.Uzmanliklar.RemoveAll(u => !yeniUzmanliklar.Contains(u.UzmanlikAlaniId));
        foreach (var uid in yeniUzmanliklar.Where(uid => hekim.Uzmanliklar.All(u => u.UzmanlikAlaniId != uid)))
            hekim.Uzmanliklar.Add(new VeterinerUzmanlik { UzmanlikAlaniId = uid });

        var yeniHizmetler = b.HizmetIdleri.Distinct().ToList();
        hekim.Hizmetler.RemoveAll(h => !yeniHizmetler.Contains(h.HizmetId));
        foreach (var hid in yeniHizmetler.Where(hid => hekim.Hizmetler.All(h => h.HizmetId != hid)))
            hekim.Hizmetler.Add(new VeterinerHizmet { HizmetId = hid });

        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Hekim bilgileri güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        var hekim = await _db.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim is null)
            return ServisSonucu.Bulunamadi("Hekim bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return ServisSonucu.Hata(
                "Bu hekimin randevu kayıtları var; muayene geçmişi korunmak için silinemez.", HataTuru.Cakisma);

        await using var islem = await _db.Database.BeginTransactionAsync();

        _db.Veterinerler.Remove(hekim);    // uzmanlık/hizmet/müsaitlik bağlantıları Cascade ile silinir
        await _db.SaveChangesAsync();

        if (hekim.Kullanici is not null)
            await _userManager.DeleteAsync(hekim.Kullanici);   // giriş hesabını da kaldır

        await islem.CommitAsync();
        return ServisSonucu.Tamam($"{hekim.Kullanici?.AdSoyad} silindi.");
    }

    public async Task<ServisSonucu> MusaitlikleriKaydetAsync(int veterinerId, List<VeterinerMusaitlik> liste)
    {
        var hekim = await _db.Veterinerler.FindAsync(veterinerId);
        if (hekim is null)
            return ServisSonucu.Bulunamadi("Hekim bulunamadı.");

        var klinikSaatleri = await _db.KlinikCalismaSaatleri
            .Where(s => s.KlinikId == hekim.KlinikId)
            .ToDictionaryAsync(s => s.Gun);

        foreach (var gunGrubu in liste.GroupBy(m => m.Gun))
        {
            var gunAdi = KlinikService.GunAdi(gunGrubu.Key);

            // Klinik o gün kapalıysa hekim de çalışamaz
            if (!klinikSaatleri.TryGetValue(gunGrubu.Key, out var klinik))
                return ServisSonucu.Hata($"{gunAdi}: klinik bu gün kapalı.");

            var sirali = gunGrubu.OrderBy(m => m.Baslangic).ToList();
            for (int i = 0; i < sirali.Count; i++)
            {
                var m = sirali[i];
                if (m.Baslangic >= m.Bitis)
                    return ServisSonucu.Hata($"{gunAdi}: başlangıç saati bitişten önce olmalıdır.");

                if (m.Baslangic < klinik.Acilis || m.Bitis > klinik.Kapanis)
                    return ServisSonucu.Hata(
                        $"{gunAdi}: aralık, klinik saatleri ({klinik.Acilis:hh\\:mm}-{klinik.Kapanis:hh\\:mm}) içinde olmalıdır.");

                // Aynı gün içinde iki aralık üst üste binmesin (ör. 09-12 ve 11-14)
                if (i > 0 && sirali[i - 1].Bitis > m.Baslangic)
                    return ServisSonucu.Hata($"{gunAdi}: müsaitlik aralıkları çakışıyor.");
            }
        }

        await _db.VeterinerMusaitlikleri.Where(m => m.VeterinerId == veterinerId).ExecuteDeleteAsync();
        foreach (var m in liste)
        {
            _db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = m.Gun,
                Baslangic = m.Baslangic,
                Bitis = m.Bitis
            });
        }
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Müsaitlik saatleri kaydedildi.");
    }

    private async Task<string?> DogrulaAsync(VeterinerBilgisi b)
    {
        b.AdSoyad = (b.AdSoyad ?? "").Trim();
        b.Email = (b.Email ?? "").Trim();
        b.Unvan = string.IsNullOrWhiteSpace(b.Unvan) ? "Vet. Hekim" : b.Unvan.Trim();

        if (b.AdSoyad.Length < 3) return "Ad soyad en az 3 karakter olmalıdır.";
        if (!b.Email.Contains('@')) return "Geçerli bir e-posta adresi girin.";

        if (!await _db.Klinikler.AnyAsync(k => k.Id == b.KlinikId))
            return "Seçilen klinik bulunamadı.";

        var uzmanliklar = b.UzmanlikIdleri.Distinct().ToList();
        if (await _db.UzmanlikAlanlari.CountAsync(u => uzmanliklar.Contains(u.Id)) != uzmanliklar.Count)
            return "Seçilen uzmanlıklardan biri bulunamadı.";

        // Hekim yalnızca KENDİ kliniğinin hizmetlerini verebilir
        var hizmetler = b.HizmetIdleri.Distinct().ToList();
        if (await _db.Hizmetler.CountAsync(h => hizmetler.Contains(h.Id) && h.KlinikId == b.KlinikId) != hizmetler.Count)
            return "Seçilen hizmetler hekimin kliniğine ait olmalıdır.";

        return null;
    }
}