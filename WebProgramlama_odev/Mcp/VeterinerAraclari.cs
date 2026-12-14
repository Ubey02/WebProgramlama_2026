using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Mcp;

/// <summary>
/// Yapay zekâ asistanının çağırabileceği ARAÇLAR (MCP tools).
///
/// Kurallar burada YAZILMAZ: her araç, MVC sayfalarının ve REST API'nin kullandığı
/// AYNI servisleri çağırır (çakışma, mesai, geçmiş tarih, "bu hayvan senin mi?" ...).
///
/// "ClaimsPrincipal kullanici" parametresi: anahtarı gönderen üye (3. adımdaki şema doldurur).
/// Yapay zekâ bu parametreyi GÖRMEZ ve değiştiremez → başkası adına işlem yapamaz.
///
/// Hata durumunda McpException fırlatılır: yapay zekâ mesajı okur ve kullanıcıya açıklar.
/// </summary>
[McpServerToolType]
public class VeterinerAraclari
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IAsiService _asiService;
    private readonly IHizmetService _hizmetService;
    private readonly IRandevuService _randevuService;

    public VeterinerAraclari(IEvcilHayvanService hayvanService, IAsiService asiService,
                             IHizmetService hizmetService, IRandevuService randevuService)
    {
        _hayvanService = hayvanService;
        _asiService = asiService;
        _hizmetService = hizmetService;
        _randevuService = randevuService;
    }

    // -----------------------------------------------------------------
    // 1) hayvanlarim  (okuma)
    // -----------------------------------------------------------------
    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan üyenin evcil hayvanlarını listeler (ad, tür, ırk, doğum tarihi).")]
    public async Task<object> Hayvanlarim(ClaimsPrincipal kullanici)
    {
        var hayvanlar = await _hayvanService.HayvanlarimAsync(kullanici.KullaniciId());
        return hayvanlar.Select(h => new
        {
            h.Ad,
            Tur = h.Tur.ToString(),
            h.Irk,
            DogumTarihi = h.DogumTarihi.ToString("dd.MM.yyyy")
        });
    }

    // -----------------------------------------------------------------
    // 2) asi_takvimi(hayvanAdi)  (okuma)
    // -----------------------------------------------------------------
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Üyenin bir evcil hayvanının geçmiş, yaklaşan ve geciken aşılarını döner. " +
                 "Örnek soru: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<object> AsiTakvimi(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı, ör. Pamuk")] string hayvanAdi)
    {
        var hayvan = await HayvaniBulAsync(kullanici, hayvanAdi);

        // Aynı servis: hayvan kartındaki aşı takvimini de bu üretir
        var sonuc = await _asiService.TakvimAsync(hayvan.Id, IslemYapan.Kimden(kullanici));
        var takvim = Basarili(sonuc);

        return new
        {
            Hayvan = hayvan.Ad,
            Yaklasan = takvim.Yaklasan.Select(AsiOzeti),
            Geciken = takvim.Geciken.Select(AsiOzeti),
            Gecmis = takvim.Gecmis.Select(AsiOzeti)
        };
    }

    // -----------------------------------------------------------------
    // 3) hizmetler  (okuma)
    // -----------------------------------------------------------------
    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Kliniklerin hizmetlerini listeler (id, ad, klinik, süre, ücret). " +
                 "uygun_saatler ve randevu_olustur için gereken hizmetId buradan bulunur.")]
    public async Task<object> Hizmetler()
    {
        var hizmetler = await _hizmetService.ListeleAsync();
        return hizmetler.Select(h => new
        {
            h.Id,
            h.Ad,
            Klinik = h.Klinik?.Ad,
            h.SureDakika,
            h.Ucret
        });
    }

    // -----------------------------------------------------------------
    // 4) uygun_saatler(hizmetId, tarih)  (okuma)
    // -----------------------------------------------------------------
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen gün, seçilen hizmet için boş olan hekimleri ve başlangıç saatlerini listeler.")]
    public async Task<object> UygunSaatler(
        [Description("Hizmet numarası (hizmetler aracından)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde, ör. 2026-12-21")] string tarih)
    {
        var gun = TarihCevir(tarih, "yyyy-MM-dd");

        // Aynı servis: "Randevu al" sayfasındaki saat düğmeleri de buradan gelir
        var sonuc = await _randevuService.UygunSaatlerAsync(hizmetId, gun);
        var hekimler = Basarili(sonuc);

        return hekimler.Select(h => new
        {
            VeterinerId = h.Veteriner.Id,
            Hekim = $"{h.Veteriner.Unvan} {h.Veteriner.Kullanici?.AdSoyad}",
            Saatler = h.Saatler.Select(s => s.ToString("HH:mm"))
        });
    }

    // -----------------------------------------------------------------
    // 5) randevu_olustur(...)  (YAZMA)
    // -----------------------------------------------------------------
    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Üyenin hayvanı için 'Onay Bekliyor' durumunda randevu oluşturur. " +
                 "Saat doluysa, klinik kapalıysa veya tarih geçmişse NEDENİNİ açıklayan hata döner. " +
                 "Oluşturmadan önce kullanıcıdan onay alın.")]
    public async Task<object> RandevuOlustur(
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı, ör. Pamuk")] string hayvanAdi,
        [Description("Hekim numarası (uygun_saatler aracından)")] int veterinerId,
        [Description("Hizmet numarası (hizmetler aracından)")] int hizmetId,
        [Description("Başlangıç, yyyy-MM-ddTHH:mm biçiminde, ör. 2026-12-21T10:00")] string baslangic,
        [Description("İsteğe bağlı not (şikâyet vb.)")] string? not = null)
    {
        var hayvan = await HayvaniBulAsync(kullanici, hayvanAdi);

        var istek = new RandevuIstegi
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = TarihCevir(baslangic, "yyyy-MM-ddTHH:mm"),
            SahipNotu = not
        };

        // Aynı servis: sitedeki randevu formu ve REST API de bunu çağırır
        var sonuc = await _randevuService.OlusturAsync(istek, IslemYapan.Kimden(kullanici));
        var randevu = Basarili(sonuc);

        return new
        {
            RandevuId = randevu.Id,
            Durum = "Onay Bekliyor",
            Baslangic = randevu.BaslangicZamani.ToString("dd.MM.yyyy HH:mm"),
            Bitis = randevu.BitisZamani.ToString("HH:mm"),
            randevu.Ucret,
            Mesaj = sonuc.Mesaj
        };
    }

    // =================================================================
    // YARDIMCILAR
    // =================================================================

    // Hayvanı ADIYLA bul, ama SADECE bu üyenin hayvanları arasında (başkasınınki bulunamaz)
    private async Task<EvcilHayvan> HayvaniBulAsync(ClaimsPrincipal kullanici, string hayvanAdi)
    {
        var hayvanlar = await _hayvanService.HayvanlarimAsync(kullanici.KullaniciId());
        var hayvan = hayvanlar.FirstOrDefault(h =>
            string.Equals(h.Ad.Trim(), hayvanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase));

        if (hayvan is null)
        {
            var adlar = hayvanlar.Count == 0 ? "kayıtlı hayvanınız yok" : string.Join(", ", hayvanlar.Select(h => h.Ad));
            throw new McpException($"'{hayvanAdi}' adında bir hayvanınız bulunamadı. Hayvanlarınız: {adlar}.");
        }
        return hayvan;
    }

    // Servis sonucu başarısızsa, servisin Türkçe mesajını yapay zekâya ilet
    private static T Basarili<T>(ServisSonucu<T> sonuc) =>
        sonuc.Basarili ? sonuc.Veri! : throw new McpException(sonuc.Mesaj ?? "İşlem yapılamadı.");

    private static DateTime TarihCevir(string metin, string bicim) =>
        DateTime.TryParseExact(metin, bicim, CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih)
            ? tarih
            : throw new McpException($"Tarih '{bicim}' biçiminde olmalı (gelen: '{metin}').");

    private static object AsiOzeti(AsiKaydi a) => new
    {
        a.AsiAdi,
        Yapildi = a.YapildigiTarih.ToString("dd.MM.yyyy"),
        SonrakiDoz = a.SonrakiDozTarihi?.ToString("dd.MM.yyyy")
    };
}