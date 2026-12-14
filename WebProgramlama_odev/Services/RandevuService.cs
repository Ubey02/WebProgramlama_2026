using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class RandevuService : IRandevuService
{
    // Uygun saatler kaç dakikalık aralıklarla önerilsin (09:00, 09:15, 09:30 ...)
    private const int SaatAdimiDakika = 15;

    // En fazla kaç gün ileriye randevu alınabilir
    private const int EnFazlaGunIleri = 90;

    // Çakışma hesabında "dolu" sayılan durumlar. Reddedilen ve iptal edilen saatler tekrar boşalır.
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    private readonly ApplicationDbContext _db;
    private readonly IKlinikService _klinikService;
    private readonly IEvcilHayvanService _hayvanService;   // "bu hayvanı görebilir mi?" kontrolü için

    public RandevuService(ApplicationDbContext db, IKlinikService klinikService, IEvcilHayvanService hayvanService)
    {
        _hayvanService = hayvanService;
        _db = db;
        _klinikService = klinikService;
    }

    // Uygun saatler
    public async Task<ServisSonucu<List<HekimUygunSaatleri>>> UygunSaatlerAsync(
        int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
            return ServisSonucu<List<HekimUygunSaatleri>>.Bulunamadi("Hizmet bulunamadı.");

        var gun = tarih.Date;
        if (gun < DateTime.Today)
            return ServisSonucu<List<HekimUygunSaatleri>>.Hata("Geçmiş bir tarih seçilemez.");
        if (gun > DateTime.Today.AddDays(EnFazlaGunIleri))
            return ServisSonucu<List<HekimUygunSaatleri>>.Hata($"En fazla {EnFazlaGunIleri} gün sonrasına randevu alınabilir.");

        // Klinik o gün açık mı?
        var klinikSaati = await _klinikService.CalismaSaatiGetirAsync(hizmet.KlinikId, gun.DayOfWeek);
        if (klinikSaati is null)
            return ServisSonucu<List<HekimUygunSaatleri>>.Tamam([],
                $"Klinik {KlinikService.GunAdi(gun.DayOfWeek)} günleri kapalı.");

        // Bu hizmeti veren hekimler + o günkü müsaitlikleri
        var hekimSorgusu = _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun.DayOfWeek))   // filtered include
            .Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId));
        if (veterinerId.HasValue)
            hekimSorgusu = hekimSorgusu.Where(v => v.Id == veterinerId.Value);
        var hekimler = await hekimSorgusu.ToListAsync();

        // Bu hekimlerin o günkü dolu randevuları: tek sorguda çekiyoruz
        var hekimIdleri = hekimler.Select(v => v.Id).ToList();
        var gunSonu = gun.AddDays(1);
        var doluRandevular = await _db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < gunSonu && r.BitisZamani > gun)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var adim = TimeSpan.FromMinutes(SaatAdimiDakika);
        var simdi = DateTime.Now;
        var sonuc = new List<HekimUygunSaatleri>();

        foreach (var hekim in hekimler)
        {
            var saatler = new List<DateTime>();
            var dolular = new List<DateTime>();
            var hekiminDolulari = doluRandevular.Where(r => r.VeterinerId == hekim.Id).ToList();

            foreach (var m in hekim.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                // Hekimin aralığını klinik saatleriyle kesiştir (ikisinin de açık olduğu zaman)
                var aralikBas = m.Baslangic > klinikSaati.Acilis ? m.Baslangic : klinikSaati.Acilis;
                var aralikBit = m.Bitis < klinikSaati.Kapanis ? m.Bitis : klinikSaati.Kapanis;

                // Hizmet süresi aralığın içine sığdığı sürece adım adım ilerle
                for (var t = aralikBas; t + sure <= aralikBit; t += adim)
                {
                    var bas = gun + t;
                    var bit = bas + sure;

                    if (bas <= simdi) continue;                       // bugünün geçmiş saatleri

                    // Çakışma: yeni.bas < mevcut.bit  ve  mevcut.bas < yeni.bit
                    var cakisiyor = hekiminDolulari.Any(r => bas < r.BitisZamani && r.BaslangicZamani < bit);
                    if (cakisiyor)
                        dolular.Add(bas);      // dolu saat: gri gösterilecek
                    else
                        saatler.Add(bas);
                }
            }

            if (saatler.Count > 0 || dolular.Count > 0)
                sonuc.Add(new HekimUygunSaatleri(hekim, saatler, dolular));
        }

        var mesaj = sonuc.All(h => h.Saatler.Count == 0) ? "Seçilen gün için boş saat kalmadı." : null;
        return ServisSonucu<List<HekimUygunSaatleri>>.Tamam(sonuc, mesaj);
    }

    // Uygunluk kontrolü: tüm kurallar burada, tek yerde
    public async Task<ServisSonucu> UygunlukKontrolAsync(RandevuIstegi istek, IslemYapan kim)
    {
        // 1) Hayvan bu kullanıcının mı? (admin herkes adına alabilir)
        var hayvan = await _db.EvcilHayvanlar.FindAsync(istek.EvcilHayvanId);
        if (hayvan is null || (!kim.Admin && hayvan.SahipId != kim.KullaniciId))
            return ServisSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        // 2) Hizmet, hekim, hekim bu hizmeti veriyor mu?
        var hizmet = await _db.Hizmetler.FindAsync(istek.HizmetId);
        if (hizmet is null)
            return ServisSonucu.Bulunamadi("Hizmet bulunamadı.");

        var hekim = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
        if (hekim is null)
            return ServisSonucu.Bulunamadi("Hekim bulunamadı.");

        var hekimAdi = $"{hekim.Unvan} {hekim.Kullanici?.AdSoyad}";
        if (hekim.Hizmetler.All(h => h.HizmetId != hizmet.Id))
            return ServisSonucu.Hata($"{hekimAdi} \"{hizmet.Ad}\" hizmetini vermiyor.");

        // Hekim, hizmetin verildiği klinikte mi çalışıyor? (formu elle değiştirmeye karşı)
        if (hekim.KlinikId != hizmet.KlinikId)
            return ServisSonucu.Hata($"{hekimAdi} bu hizmetin verildiği klinikte çalışmıyor.");

        // 3) Tarih kontrolleri
        var bas = istek.BaslangicZamani;

        var bit = bas.AddMinutes(hizmet.SureDakika);     // ← SÜRE ÇAKIŞMA HESABINA DAHİL
        var gunAdi = KlinikService.GunAdi(bas.DayOfWeek);

        if (bas <= DateTime.Now)
            return ServisSonucu.Hata("Geçmiş bir saate randevu alınamaz.");
        if (bas.Date > DateTime.Today.AddDays(EnFazlaGunIleri))
            return ServisSonucu.Hata($"En fazla {EnFazlaGunIleri} gün sonrasına randevu alınabilir.");
        if (bit.Date != bas.Date)
            return ServisSonucu.Hata("Randevu gün içinde bitmelidir.");

        // 4) Klinik açık mı, randevu çalışma saatleri içinde mi?
        var klinikSaati = await _klinikService.CalismaSaatiGetirAsync(hizmet.KlinikId, bas.DayOfWeek);
        if (klinikSaati is null)
            return ServisSonucu.Hata($"Klinik {gunAdi} günleri kapalı.");
        if (bas.TimeOfDay < klinikSaati.Acilis || bit.TimeOfDay > klinikSaati.Kapanis)
            return ServisSonucu.Hata(
                $"Klinik {gunAdi} günü {klinikSaati.Acilis:hh\\:mm}-{klinikSaati.Kapanis:hh\\:mm} arası açık. " +
                $"{hizmet.SureDakika} dakikalık hizmet bu saatlere sığmıyor.");

        // 5) Hekim o saat aralığının tamamında müsait mi?
        var musait = hekim.Musaitlikler.Any(m =>
            m.Gun == bas.DayOfWeek && m.Baslangic <= bas.TimeOfDay && bit.TimeOfDay <= m.Bitis);
        if (!musait)
        {
            var gunAraliklari = hekim.Musaitlikler
                .Where(m => m.Gun == bas.DayOfWeek)
                .OrderBy(m => m.Baslangic)
                .Select(m => $"{m.Baslangic:hh\\:mm}-{m.Bitis:hh\\:mm}")
                .ToList();
            var aciklama = gunAraliklari.Count == 0
                ? $"{gunAdi} günü çalışmıyor"
                : $"{gunAdi} günü yalnızca {string.Join(", ", gunAraliklari)} arası müsait";
            return ServisSonucu.Hata(
                $"{hekimAdi} {aciklama}. Seçilen saat: {bas:HH\\:mm}-{bit:HH\\:mm}.");
        }

        // 6) Hekimin başka bir randevusuyla çakışıyor mu?
        var hekimCakisma = await _db.Randevular
            .Where(r => r.VeterinerId == hekim.Id
                        && AktifDurumlar.Contains(r.Durum)
                        && bas < r.BitisZamani && r.BaslangicZamani < bit)
            .OrderBy(r => r.BaslangicZamani)
            .FirstOrDefaultAsync();
        if (hekimCakisma is not null)
            return ServisSonucu.Hata(
                $"{hekimAdi} {hekimCakisma.BaslangicZamani:HH\\:mm}-{hekimCakisma.BitisZamani:HH\\:mm} arası dolu. " +
                $"{hizmet.SureDakika} dakikalık \"{hizmet.Ad}\" bu saate sığmıyor.",
                HataTuru.Cakisma);

        // 7) Hayvanın aynı saatte başka bir randevusu var mı? (başka bir hekimde bile olsa)
        var hayvanCakisma = await _db.Randevular
            .Where(r => r.EvcilHayvanId == hayvan.Id
                        && AktifDurumlar.Contains(r.Durum)
                        && bas < r.BitisZamani && r.BaslangicZamani < bit)
            .FirstOrDefaultAsync();
        if (hayvanCakisma is not null)
            return ServisSonucu.Hata(
                $"{hayvan.Ad} için {hayvanCakisma.BaslangicZamani:HH\\:mm}-{hayvanCakisma.BitisZamani:HH\\:mm} arası zaten bir randevu var.",
                HataTuru.Cakisma);

        return ServisSonucu.Tamam();
    }

    // Oluşturma
    public async Task<ServisSonucu<Randevu>> OlusturAsync(RandevuIstegi istek, IslemYapan kim)
    {
        // Saniyeleri temizle (14:00:37 → 14:00:00)
        istek.BaslangicZamani = new DateTime(
            istek.BaslangicZamani.Year, istek.BaslangicZamani.Month, istek.BaslangicZamani.Day,
            istek.BaslangicZamani.Hour, istek.BaslangicZamani.Minute, 0);

        // Not sınırı burada da var: MCP ve asistan, formdaki [StringLength] kuralından geçmez
        if (istek.SahipNotu?.Trim().Length > 500)
            return ServisSonucu<Randevu>.Hata("Hekime not en fazla 500 karakter olabilir.");

        var kontrol = await UygunlukKontrolAsync(istek, kim);
        if (!kontrol.Basarili)
            return ServisSonucu<Randevu>.Hata(kontrol.Mesaj!, kontrol.HataTuru);

        var hizmet = (await _db.Hizmetler.FindAsync(istek.HizmetId))!;

        var randevu = new Randevu
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            VeterinerId = istek.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicZamani = istek.BaslangicZamani,
            BitisZamani = istek.BaslangicZamani.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,                 // o anki süre ve ücretin KOPYASI
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,                 // her randevu "Bekliyor" doğar
            SahipNotu = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim(),
            OlusturmaTarihi = DateTime.Now
        };

        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        return ServisSonucu<Randevu>.Tamam(randevu,
            $"Randevunuz {randevu.BaslangicZamani:dd.MM.yyyy HH:mm} için oluşturuldu ve onay bekliyor.");
    }

    // Listeleme
    private IQueryable<Randevu> TamSorgu() =>
        _db.Randevular
           .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
           .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
           .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)     // randevunun yapılacağı klinik
           .Include(r => r.MuayeneNotu);


    public Task<List<Randevu>> RandevularimAsync(string sahipId) =>
        TamSorgu()
            .Where(r => r.EvcilHayvan!.SahipId == sahipId)          // ← IDOR koruması
            .OnceIslemBekleyenler()
            .ToListAsync();

    public Task<List<Randevu>> HekimRandevulariAsync(string hekimKullaniciId, RandevuDurumu? durum = null,
                                                     DateTime? baslangic = null, DateTime? bitis = null)
    {
        var sorgu = TamSorgu().Where(r => r.Veteriner!.KullaniciId == hekimKullaniciId);   // yalnızca kendi randevuları

        // Her filtre yalnızca değer verildiyse eklenir
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);
        if (baslangic.HasValue) sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value);
        if (bitis.HasValue) sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value);

        return sorgu.OnceIslemBekleyenler().ToListAsync();
    }

    public async Task<HekimSayaclari> HekimSayaclariAsync(string hekimKullaniciId)
    {
        var simdi = DateTime.Now;
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var yediGunSonra = simdi.AddDays(7);

        var sorgu = _db.Randevular.Where(r => r.Veteriner!.KullaniciId == hekimKullaniciId);

        return new HekimSayaclari(
            Bugun: await sorgu.CountAsync(r => AktifDurumlar.Contains(r.Durum)
                                               && r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin),
            Bekleyen: await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani > simdi),
            Yaklasan7Gun: await sorgu.CountAsync(r => AktifDurumlar.Contains(r.Durum)
                                                      && r.BaslangicZamani > simdi && r.BaslangicZamani < yediGunSonra),
            Tamamlanan: await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi));
    }

    public Task<List<Randevu>> TumuAsync(RandevuDurumu? durum = null, int? veterinerId = null,
                                         DateTime? baslangic = null, DateTime? bitis = null, int? klinikId = null)
    {
        var sorgu = TamSorgu();
        if (klinikId.HasValue) sorgu = sorgu.Where(r => r.Hizmet!.KlinikId == klinikId.Value);
        if (durum.HasValue) sorgu = sorgu.Where(r => r.Durum == durum.Value);
        if (veterinerId.HasValue) sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        if (baslangic.HasValue) sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.Date);
        if (bitis.HasValue) sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));
        return sorgu.OnceIslemBekleyenler().ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, IslemYapan kim)
    {
        var r = await TamSorgu().FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return null;

        // Görebilenler: admin, hayvanın sahibi, randevunun hekimi
        var yetkili = kim.Admin
                      || r.EvcilHayvan!.SahipId == kim.KullaniciId
                      || r.Veteriner!.KullaniciId == kim.KullaniciId;
        return yetkili ? r : null;
    }

    public async Task<List<Randevu>?> HayvanGecmisiAsync(int hayvanId, IslemYapan kim)
    {
        // Sahip, admin veya bu hayvanla randevusu olan hekim görebilir
        if (!await _hayvanService.ErisimVarMiAsync(hayvanId, kim))
            return null;

        // Tıbbi geçmiş bütün olarak görünür: başka hekimlerin muayeneleri de (doğru tedavi için gerekli)
        return await TamSorgu()
            .Where(r => r.EvcilHayvanId == hayvanId)
            .OnceIslemBekleyenler()
            .ToListAsync();
    }

    // Durum değişiklikleri

    // Onay/ret/not: yalnızca admin veya randevunun kendi hekimi
    private async Task<Randevu?> HekimIcinGetirAsync(int id, IslemYapan kim)
    {
        var r = await _db.Randevular
            .Include(x => x.Veteriner)
            .Include(x => x.MuayeneNotu)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return null;
        return kim.Admin || r.Veteriner!.KullaniciId == kim.KullaniciId ? r : null;
    }

    public async Task<ServisSonucu> OnaylaAsync(int id, IslemYapan kim)
    {
        var r = await HekimIcinGetirAsync(id, kim);
        if (r is null) return ServisSonucu.Bulunamadi("Randevu bulunamadı.");

        if (r.Durum != RandevuDurumu.Bekliyor)
            return ServisSonucu.Hata("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");
        if (r.BaslangicZamani <= DateTime.Now)
            return ServisSonucu.Hata("Saati geçmiş bir randevu onaylanamaz.");

        r.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Randevu onaylandı.");
    }

    public async Task<ServisSonucu> ReddetAsync(int id, string neden, IslemYapan kim)
    {
        var r = await HekimIcinGetirAsync(id, kim);
        if (r is null) return ServisSonucu.Bulunamadi("Randevu bulunamadı.");

        // Ret = "talebe hayır". Yalnızca onay bekleyen randevu reddedilir;
        // onaylanmış randevudan vazgeçmek "iptal"dir (IptalEtAsync).
        if (r.Durum != RandevuDurumu.Bekliyor)
            return ServisSonucu.Hata("Yalnızca onay bekleyen randevular reddedilebilir. Onaylanmış randevu iptal edilebilir.");

        neden = (neden ?? "").Trim();
        if (neden.Length < 3)
            return ServisSonucu.Hata("Lütfen ret nedenini yazın (en az 3 karakter).");
        if (neden.Length > 500)   // veritabanı sütunu 500 karakter
            return ServisSonucu.Hata("Ret nedeni en fazla 500 karakter olabilir.");

        r.Durum = RandevuDurumu.Reddedildi;
        r.RedNedeni = neden;
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Randevu reddedildi. Saat tekrar boşa çıktı.");
    }

    public async Task<ServisSonucu> IptalEtAsync(int id, IslemYapan kim)
    {
        var r = await _db.Randevular
            .Include(x => x.EvcilHayvan)
            .Include(x => x.Veteriner)
            .FirstOrDefaultAsync(x => x.Id == id);

        // İptal: hayvanın sahibi, randevunun kendi hekimi veya admin (başkası 404 görür)
        var yetkili = r is not null &&
            (kim.Admin
             || r.EvcilHayvan!.SahipId == kim.KullaniciId
             || (kim.Veteriner && r.Veteriner!.KullaniciId == kim.KullaniciId));
        if (!yetkili || r is null)
            return ServisSonucu.Bulunamadi("Randevu bulunamadı.");

        if (r.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return ServisSonucu.Hata("Yalnızca bekleyen veya onaylı randevular iptal edilebilir.");
        if (r.BaslangicZamani <= DateTime.Now)
            return ServisSonucu.Hata("Saati geçmiş bir randevu iptal edilemez.");

        r!.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam(r.EvcilHayvan!.SahipId == kim.KullaniciId
            ? "Randevunuz iptal edildi."
            : "Randevu iptal edildi. Saat tekrar boşa çıktı.");
    }

    // Muayene yalnızca randevunun kendi süresi içinde yapılabilir: başlangıç ≤ şimdi ≤ bitiş.
    // Sayfalardaki "Muayene et" düğmeleri de bu kuralı kullanır (kural tek yerde).
    public static bool MuayeneZamaniMi(Randevu r, DateTime simdi) =>
        r.Durum == RandevuDurumu.Onaylandi && r.BaslangicZamani <= simdi && simdi <= r.BitisZamani;

    // Onaylanmadan saati gelen randevu artık yapılamaz: "Onay Bekliyor"da takılı kalmasın.
    // Üye, Randevularım sayfasında durumunu "İptal Edildi" ve nedenini görür.
    public const string OtomatikIptalNedeni = "Randevu saatine kadar onaylanmadığı için otomatik olarak iptal edildi.";
    public const string MuayeneYapilmadiNedeni = "Randevu süresi içinde muayene yapılmadığı için otomatik olarak iptal edildi.";

    public async Task<int> SuresiGecenleriIptalEtAsync()
    {
        var simdi = DateTime.Now;

        // ExecuteUpdate: kayıtları belleğe almadan tek bir SQL UPDATE komutu çalıştırır
        // 1) Saati geldiği hâlde onaylanmamış
        var onaysiz = await _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Bekliyor && r.BaslangicZamani <= simdi)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Durum, RandevuDurumu.IptalEdildi)
                .SetProperty(r => r.RedNedeni, OtomatikIptalNedeni));

        // 2) Onaylanmış ama süresi bitene kadar muayene edilmemiş (artık muayene edilemez)
        var muayenesiz = await _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.BitisZamani < simdi)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Durum, RandevuDurumu.IptalEdildi)
                .SetProperty(r => r.RedNedeni, MuayeneYapilmadiNedeni));

        return onaysiz + muayenesiz;
    }

    public async Task<ServisSonucu> MuayeneNotuKaydetAsync(int randevuId, MuayeneNotu not, IslemYapan kim)
    {
        var r = await HekimIcinGetirAsync(randevuId, kim);
        if (r is null) return ServisSonucu.Bulunamadi("Randevu bulunamadı.");

        if (r.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return ServisSonucu.Hata("Muayene notu yalnızca onaylanmış randevulara girilebilir.");
        var simdi = DateTime.Now;
        if (r.BaslangicZamani > simdi)
            return ServisSonucu.Hata("Randevu saati gelmeden muayene notu girilemez.");
        // Yeni muayene yalnızca randevu süresi içinde; tamamlanmış muayenenin notu sonradan düzeltilebilir
        if (r.Durum == RandevuDurumu.Onaylandi && simdi > r.BitisZamani)
            return ServisSonucu.Hata($"Randevu süresi ({r.BaslangicZamani:HH:mm}–{r.BitisZamani:HH:mm}) doldu, muayene notu girilemez.");

        not.Tani = (not.Tani ?? "").Trim();
        if (not.Tani.Length < 2)
            return ServisSonucu.Hata("Tanı alanı zorunludur.");

        if (r.MuayeneNotu is null)
        {
            r.MuayeneNotu = new MuayeneNotu
            {
                Sikayet = not.Sikayet,
                Tani = not.Tani,
                Tedavi = not.Tedavi,
                Not = not.Not,
                OlusturmaTarihi = DateTime.Now
            };
        }
        else   // daha önce girilmişse güncelle
        {
            r.MuayeneNotu.Sikayet = not.Sikayet;
            r.MuayeneNotu.Tani = not.Tani;
            r.MuayeneNotu.Tedavi = not.Tedavi;
            r.MuayeneNotu.Not = not.Not;
        }

        r.Durum = RandevuDurumu.Tamamlandi;     // not girilince randevu tamamlanır
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam("Muayene notu kaydedildi, randevu tamamlandı.");
    }
}