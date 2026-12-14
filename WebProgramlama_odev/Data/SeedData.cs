using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Data;

/// <summary>
/// Uygulama her açıldığında çalışır. Eksik olanı ekler, var olana dokunmaz.
/// Kullanıcılar burada oluşturulur, çünkü şifreyi hash'leyen (güvenli biçimde saklayan)
/// UserManager'dır. HasData şifre hash'leyemez.
/// </summary>
public static class SeedData
{
    // Rol adlarını tek yerde tutuyoruz. [Authorize(Roles = SeedData.RolAdmin)] diye kullanacağız.
    public const string RolAdmin = "Admin";
    public const string RolVeteriner = "Veteriner";
    public const string RolUye = "Uye";

    private static readonly DayOfWeek[] HaftaIci =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

    public static async Task BaslatAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Veritabanı yoksa oluşturur, eksik migration varsa uygular (ilk kurulumda Update-Database gerekmez)
        await db.Database.MigrateAsync();

        // Muayene test randevusu varsayılan olarak kapalı; appsettings.json'da
        // "OrnekVeri:MuayeneTestRandevusu": true yapılırsa her açılışta eklenir (sunum/deneme için).
        var testRandevusu = services.GetRequiredService<IConfiguration>()
            .GetValue<bool>("OrnekVeri:MuayeneTestRandevusu");

        // 1) Roller
        foreach (var rol in new[] { RolAdmin, RolVeteriner, RolUye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Kullanıcılar (e-posta / şifre)
        await KullaniciOlusturAsync(userManager, "b231210574@sakarya.edu.tr", "sau", "Sistem Yöneticisi", RolAdmin);

        var vetAyse = await KullaniciOlusturAsync(userManager, "ayse.yilmaz@vetklinik.com", "vet123", "Ayşe Yılmaz", RolVeteriner);
        var vetMehmet = await KullaniciOlusturAsync(userManager, "mehmet.kaya@vetklinik.com", "vet123", "Mehmet Kaya", RolVeteriner);
        var vetElif = await KullaniciOlusturAsync(userManager, "elif.sahin@vetklinik.com", "vet123", "Elif Şahin", RolVeteriner);

        // Adapazarı hekimi: ayrı kontrol, çünkü ilk iki hekim daha önce eklenmiş olabilir
        if (!await db.Veterinerler.AnyAsync(v => v.KlinikId == 2))
        {
            db.Veterinerler.Add(new Veteriner
            {
                KullaniciId = vetElif.Id,
                KlinikId = 2,
                Unvan = "Vet. Hekim",
                Biyografi = "Kedi-köpek iç hastalıkları ve koruyucu hekimlik.",
                Uzmanliklar = [new() { UzmanlikAlaniId = 1 }, new() { UzmanlikAlaniId = 5 }],   // Küçük Hayvan, İç Hastalıkları
                Hizmetler = [new() { HizmetId = 7 }, new() { HizmetId = 8 }, new() { HizmetId = 9 }, new() { HizmetId = 10 }],
                // Hafta içi 08:30-17:30, Cumartesi 10:00-14:00 (klinik saatleriyle aynı)
                Musaitlikler =
                [
                    .. HaftaIci.Select(g => new VeterinerMusaitlik { Gun = g, Baslangic = new TimeSpan(8, 30, 0), Bitis = new TimeSpan(17, 30, 0) }),
                    .. Aralik([DayOfWeek.Saturday], 10, 14)
                ]
            });
            await db.SaveChangesAsync();
        }

        var uyeZeynep = await KullaniciOlusturAsync(userManager, "zeynep@test.com", "uye123", "Zeynep Demir", RolUye);
        var uyeCan = await KullaniciOlusturAsync(userManager, "can@test.com", "uye123", "Can Öztürk", RolUye);

        // Örnek veriler daha önce eklendiyse tekrar ekleme. Serdivan hekimlerine bakıyoruz:
        // Adapazarı hekimi yukarıda zaten eklendiği için "hiç hekim var mı?" sorusu boş veritabanında da "evet" derdi.
        if (await db.Veterinerler.AnyAsync(v => v.KlinikId == 1))
        {
            if (testRandevusu)
                await MuayeneTestRandevusuAsync(db, vetElif.Id, uyeZeynep.Id);
            return;
        }

        // 3) Veterinerler: uzmanlık, verdiği hizmetler ve müsaitlik
        // (Id'ler HasData'dan: Hizmet 1-6, Uzmanlık 1-5, Klinik 1)
        var ayse = new Veteriner
        {
            KullaniciId = vetAyse.Id,
            KlinikId = 1,
            Unvan = "Uzm. Vet. Hekim",
            Biyografi = "Kedi ve köpek hastalıkları, deri hastalıkları.",
            Uzmanliklar = [new() { UzmanlikAlaniId = 1 }, new() { UzmanlikAlaniId = 4 }],              // Küçük Hayvan, Dermatoloji
            Hizmetler = [new() { HizmetId = 1 }, new() { HizmetId = 2 }, new() { HizmetId = 5 }, new() { HizmetId = 6 }],
            // Hafta içi 09:00-12:00 ve 13:00-17:00 (öğle arası var)
            Musaitlikler = [.. Aralik(HaftaIci, 9, 12), .. Aralik(HaftaIci, 13, 17)]
        };

        var mehmet = new Veteriner
        {
            KullaniciId = vetMehmet.Id,
            KlinikId = 1,
            Unvan = "Vet. Hekim",
            Biyografi = "Cerrahi operasyonlar ve egzotik hayvanlar.",
            Uzmanliklar = [new() { UzmanlikAlaniId = 2 }, new() { UzmanlikAlaniId = 3 }],              // Egzotik, Cerrahi
            Hizmetler = [new() { HizmetId = 1 }, new() { HizmetId = 3 }, new() { HizmetId = 4 }, new() { HizmetId = 6 }],
            // Hafta içi 10:00-18:00, Cumartesi 10:00-16:00
            Musaitlikler = [.. Aralik(HaftaIci, 10, 18), .. Aralik([DayOfWeek.Saturday], 10, 16)]
        };

        // 4) Evcil hayvanlar ve aşılar
        // Tarihler bugüne göre: uygulama ne zaman açılırsa açılsın "yaklaşan aşı" olsun.
        var bugun = DateTime.Today;

        var pamuk = new EvcilHayvan
        {
            SahipId = uyeZeynep.Id,
            Ad = "Pamuk",
            Tur = HayvanTuru.Kedi,
            Irk = "Van Kedisi",
            DogumTarihi = new DateTime(2022, 3, 10),
            Kilo = 4.2,
            AsiKayitlari =
            [
                new() { AsiAdi = "Karma Aşı (FVRCP)", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddMonths(1) },
                new() { AsiAdi = "Kuduz",             YapildigiTarih = bugun.AddMonths(-10), SonrakiDozTarihi = bugun.AddMonths(2) },
                new() { AsiAdi = "İç Parazit",        YapildigiTarih = bugun.AddMonths(-2),  SonrakiDozTarihi = bugun.AddDays(10) }
            ]
        };

        var karabas = new EvcilHayvan
        {
            SahipId = uyeZeynep.Id,
            Ad = "Karabaş",
            Tur = HayvanTuru.Kopek,
            Irk = "Kangal",
            DogumTarihi = new DateTime(2020, 7, 1),
            Kilo = 38,
            AsiKayitlari =
            [
                new() { AsiAdi = "Karma Aşı (DHPPi+L)", YapildigiTarih = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) },
                new() { AsiAdi = "Kuduz",               YapildigiTarih = bugun.AddMonths(-3), SonrakiDozTarihi = bugun.AddMonths(9) }
            ]
        };

        // Başka bir üyenin hayvanı: "Zeynep, Can'ın hayvanını göremesin" (IDOR) testi için.
        var boncuk = new EvcilHayvan
        {
            SahipId = uyeCan.Id,
            Ad = "Boncuk",
            Tur = HayvanTuru.Kus,
            Irk = "Muhabbet Kuşu",
            DogumTarihi = new DateTime(2024, 5, 20),
            Kilo = 0.04
        };

        // 5) Örnek randevular: biri tamamlanmış (muayene notlu), biri bekliyor
        var gecmis = IsGunu(bugun.AddDays(-7)).AddHours(10);      // geçen hafta 10:00
        var tamamlanan = new Randevu
        {
            EvcilHayvan = pamuk,
            Veteriner = ayse,
            HizmetId = 1,                     // Genel Muayene
            BaslangicZamani = gecmis,
            SureDakika = 30,
            BitisZamani = gecmis.AddMinutes(30),
            Ucret = 750m,
            Durum = RandevuDurumu.Tamamlandi,
            MuayeneNotu = new MuayeneNotu
            {
                Sikayet = "İki gündür iştahsızlık",
                Tani = "Hafif gastrit",
                Tedavi = "3 gün diyet mama, probiyotik",
                Not = "1 hafta sonra kontrol önerildi."
            }
        };

        var gelecek = IsGunu(bugun.AddDays(3)).AddHours(14);      // birkaç gün sonra 14:00
        var bekleyen = new Randevu
        {
            EvcilHayvan = karabas,
            Veteriner = mehmet,
            HizmetId = 4,                     // Diş Temizliği
            BaslangicZamani = gelecek,
            SureDakika = 60,
            BitisZamani = gelecek.AddMinutes(60),
            Ucret = 2500m,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = "Ağız kokusu var."
        };

        db.AddRange(ayse, mehmet, pamuk, karabas, boncuk, tamamlanan, bekleyen);
        await db.SaveChangesAsync();

        // İlk kurulumda hayvanlar yukarıda yeni eklendi; istenmişse muayene test randevusunu da ekle
        if (testRandevusu)
            await MuayeneTestRandevusuAsync(db, vetElif.Id, uyeZeynep.Id);
    }

    // Kullanıcı yoksa oluşturur, role ekler. Varsa olanı döndürür.
    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager, string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici is null)
        {
            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                AdSoyad = adSoyad
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(
                    $"{email} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
            await userManager.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }

    // Verilen günler için aynı saat aralığında müsaitlik satırları üretir.
    private static IEnumerable<VeterinerMusaitlik> Aralik(DayOfWeek[] gunler, int basSaat, int bitSaat) =>
        gunler.Select(g => new VeterinerMusaitlik
        {
            Gun = g,
            Baslangic = TimeSpan.FromHours(basSaat),
            Bitis = TimeSpan.FromHours(bitSaat)
        });

    // Hafta sonuna denk gelirse pazartesiye kaydırır.
    private static DateTime IsGunu(DateTime tarih)
    {
        while (tarih.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            tarih = tarih.AddDays(1);
        return tarih;
    }

    // Muayene ekranını denemek için (Elif · Pamuk): şu an süresi devam eden, onaylı bir randevu.
    // Muayene yalnızca randevu süresi içinde yapılabildiği için randevu, uygulamanın açıldığı dakikada başlar.
    // Uygulama her açıldığında bakılır: süresi devam eden test randevusu yoksa yenisi eklenir.
    // (Süresi dolan test randevusunu arka plan görevi "muayene yapılmadı" diye iptal eder.)
    private static async Task MuayeneTestRandevusuAsync(ApplicationDbContext db, string elifKullaniciId, string zeynepId)
    {
        const string muayeneTestNotu = "Örnek veri: muayene ekranı testi";
        var simdi = DateTime.Now;
        if (await db.Randevular.AnyAsync(r => r.SahipNotu == muayeneTestNotu
                                              && r.Durum == RandevuDurumu.Onaylandi && r.BitisZamani > simdi))
            return;

        var elifKaydi = await db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == elifKullaniciId);
        var pamukKaydi = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.SahipId == zeynepId && h.Ad == "Pamuk");
        var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Id == 7);   // Genel Muayene (Adapazarı, 30 dk)
        if (elifKaydi is null || pamukKaydi is null || hizmet is null)
            return;

        var bas = simdi.Date.AddHours(simdi.Hour).AddMinutes(simdi.Minute);   // saniyesiz: 19:52
        var bit = bas.AddMinutes(hizmet.SureDakika);

        // Elif'in ya da Pamuk'un bu aralıkta aktif randevusu varsa ekleme (çakışma olmasın)
        var dolu = await db.Randevular.AnyAsync(r =>
            (r.VeterinerId == elifKaydi.Id || r.EvcilHayvanId == pamukKaydi.Id) &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
            r.BaslangicZamani < bit && bas < r.BitisZamani);
        if (dolu) return;

        db.Randevular.Add(new Randevu
        {
            EvcilHayvanId = pamukKaydi.Id,
            VeterinerId = elifKaydi.Id,
            HizmetId = hizmet.Id,
            BaslangicZamani = bas,
            SureDakika = hizmet.SureDakika,
            BitisZamani = bit,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Onaylandi,
            SahipNotu = muayeneTestNotu,
            OlusturmaTarihi = simdi.AddDays(-1)
        });
        await db.SaveChangesAsync();
    }
}
