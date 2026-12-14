using System.ComponentModel.DataAnnotations;
using System.Reflection;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Helpers;

/// <summary>
/// View'larda tekrar tekrar lazım olan küçük görünüm yardımcıları.
/// İş kuralı değil, yalnızca görünüm (renk, metin) üretir.
/// </summary>
public static class GorunumYardimcisi
{
    /// <summary>
    /// Enum'un [Display(Name = "...")] adını döndürür: RandevuDurumu.Onaylandi → "Onaylandı"
    /// Kullanım: @r.Durum.GorunenAd()
    /// </summary>
    public static string GorunenAd(this Enum deger)
    {
        var alan = deger.GetType().GetField(deger.ToString());
        return alan?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();
    }

    /// <summary>Randevu durumuna göre rozet sınıfı (renkleri site.css'te tanımlı).</summary>
    public static string DurumRenk(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "rozet rozet-bekliyor",
        RandevuDurumu.Onaylandi => "rozet rozet-onayli",
        RandevuDurumu.Tamamlandi => "rozet rozet-tamam",
        RandevuDurumu.Reddedildi => "rozet rozet-red",
        RandevuDurumu.IptalEdildi => "rozet rozet-iptal",
        _ => "rozet"
    };

    /// <summary>Türüne göre küçük simge.</summary>
    public static string TurSimge(HayvanTuru tur) => tur switch
    {
        HayvanTuru.Kedi => "🐱",
        HayvanTuru.Kopek => "🐶",
        HayvanTuru.Kus => "🐦",
        HayvanTuru.Tavsan => "🐰",
        HayvanTuru.Kemirgen => "🐹",
        HayvanTuru.Surungen => "🦎",
        _ => "🐾"
    };

    /// <summary>Doğum tarihinden yaş metni: "3 yaş 2 ay", "5 aylık"</summary>
    public static string Yas(DateTime dogumTarihi)
    {
        var bugun = DateTime.Today;
        var ay = (bugun.Year - dogumTarihi.Year) * 12 + bugun.Month - dogumTarihi.Month;
        if (bugun.Day < dogumTarihi.Day) ay--;
        if (ay < 0) ay = 0;

        var yil = ay / 12;
        var kalanAy = ay % 12;

        if (yil == 0) return ay == 0 ? "Yeni doğmuş" : $"{ay} aylık";
        return kalanAy == 0 ? $"{yil} yaş" : $"{yil} yaş {kalanAy} ay";
    }

    /// <summary>Sonraki aşı tarihine göre: geçmiş → kırmızı, 30 gün içinde → sarı, uzak → yeşil</summary>
    public static string AsiRenk(DateTime? sonrakiDoz)
    {
        if (sonrakiDoz is null) return "rozet rozet-iptal";
        var kalanGun = (sonrakiDoz.Value.Date - DateTime.Today).TotalDays;
        return kalanGun < 0 ? "rozet rozet-red"
             : kalanGun <= 30 ? "rozet rozet-bekliyor"
             : "rozet rozet-tamam";
    }

    // Çalışma saatlerini kısa metne çevirir: "Pzt–Cum 09:00–18:00 · Cmt 10:00–16:00"
    private static readonly string[] KisaGunler = ["Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz"];

    // Tek bir günün kısa adı (Pazartesi → "Pzt", Pazar → "Paz")
    public static string KisaGun(DayOfWeek g) => KisaGunler[((int)g + 6) % 7];

    public static string SaatOzeti(IEnumerable<KlinikCalismaSaati> saatler)
    {
        // DayOfWeek'te Pazar = 0. Pazartesi'yi 0 yapıyoruz ki sıralama Pzt'den başlasın.
        static int Sira(DayOfWeek g) => ((int)g + 6) % 7;

        var parcalar = saatler
            .OrderBy(s => Sira(s.Gun))
            .GroupBy(s => (s.Acilis, s.Kapanis))          // aynı saatlerde açık olan günleri grupla
            .Select(g =>
            {
                var gunler = g.Select(s => Sira(s.Gun)).ToList();
                var ardisik = gunler.Count > 2 && gunler[^1] - gunler[0] == gunler.Count - 1;
                var gunMetni = ardisik
                    ? $"{KisaGunler[gunler[0]]}–{KisaGunler[gunler[^1]]}"
                    : string.Join(", ", gunler.Select(i => KisaGunler[i]));
                return $"{gunMetni} {g.Key.Acilis:hh\\:mm}–{g.Key.Kapanis:hh\\:mm}";
            });

        var metin = string.Join(" · ", parcalar);
        return metin.Length == 0 ? "Çalışma saati girilmemiş" : metin;
    }
}