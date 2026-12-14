using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services;
using System.ComponentModel.DataAnnotations;
using WebProgramlama_odev.Helpers;

namespace WebProgramlama_odev.Models.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya verdiği paketin kalıbı.
// Entity'nin tamamını değil, sadece gösterilmesi gereken alanları taşır.
//
// record: sadece veri taşıyan, kısa yazılan sınıf türü.
// Parantez içindeki her alan, JSON'da bir alana dönüşür (AdSoyad → "adSoyad").

/// <summary>API'nin verdiği hekim bilgisi.</summary>
public record HekimDto(
    int Id,
    string AdSoyad,
    string Unvan,
    string Klinik,
    string? Biyografi,
    List<string> Uzmanliklar,
    List<string> Hizmetler,
    List<string> CalismaGunleri)
{
    // Entity → DTO dönüşümü tek yerde: her API ucu bunu çağırır
    public static HekimDto Olustur(Veteriner v) => new(
        v.Id,
        v.Kullanici?.AdSoyad ?? "",
        v.Unvan,
        v.Klinik?.Ad ?? "",
        v.Biyografi,
        v.Uzmanliklar.Select(u => u.UzmanlikAlani?.Ad ?? "").ToList(),
        v.Hizmetler.Select(h => h.Hizmet?.Ad ?? "").ToList(),
        v.Musaitlikler
            .Select(m => m.Gun).Distinct()
            .OrderBy(g => g == DayOfWeek.Sunday ? 7 : (int)g)   // Pazartesi başta, Pazar sonda
            .Select(KlinikService.GunAdi)
            .ToList());
}

/// <summary>API'nin verdiği hizmet bilgisi.</summary>
public record HizmetDto(
    int Id,
    string Ad,
    string Klinik,
    string? Aciklama,
    int SureDakika,
    decimal Ucret)
{
    public static HizmetDto Olustur(Hizmet h) => new(
        h.Id,
        h.Ad,
        h.Klinik?.Ad ?? "",
        h.Aciklama,
        h.SureDakika,
        h.Ucret);
}


/// <summary>
/// Giriş DTO'su: API ile randevu almak için gönderilecek bilgiler.
/// Kurallar ([Required], [Range]) uymazsa [ApiController] otomatik 400 döner.
/// Sahip bilgisi yok: randevu her zaman giriş yapan üye adına alınır (başkası adına alınamaz).
/// </summary>
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçilmeli.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim seçilmeli.")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçilmeli.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunlu.")]
    public DateTime? BaslangicZamani { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? SahipNotu { get; set; }
}

/// <summary>çıkış DTO'su: API'nin verdiği randevu bilgisi.</summary>
public record RandevuDto(
    int Id,
    string Hayvan,
    string Hekim,
    string Hizmet,
    string Klinik,
    DateTime BaslangicZamani,
    DateTime BitisZamani,
    decimal Ucret,
    string Durum)
{
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id,
        r.EvcilHayvan?.Ad ?? "",
        r.Veteriner?.Kullanici?.AdSoyad ?? "",
        r.Hizmet?.Ad ?? "",
        r.Hizmet?.Klinik?.Ad ?? "",
        r.BaslangicZamani,
        r.BitisZamani,
        r.Ucret,
        r.Durum.GorunenAd());          // enum → "Onay Bekliyor"
}


/// <summary>Asistana gönderilen sohbetteki tek mesaj.</summary>
public class SohbetMesajiDto
{
    // Sadece iki değer kabul edilir: "kullanici" ya da "asistan"
    [Required, RegularExpression("^(kullanici|asistan)$", ErrorMessage = "Rol 'kullanici' ya da 'asistan' olmalı.")]
    public string Rol { get; set; } = "";

    [Required(ErrorMessage = "Mesaj boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Bir mesaj en fazla 2000 karakter olabilir.")]
    public string Metin { get; set; } = "";
}

/// <summary>giriş: POST /api/asistan gövdesi (sohbet geçmişi).</summary>
public class AsistanIstegiDto
{
    [Required, MinLength(1, ErrorMessage = "En az bir mesaj gönderilmeli.")]
    [MaxLength(30, ErrorMessage = "Sohbet en fazla 30 mesaj olabilir.")]
    public List<SohbetMesajiDto> Mesajlar { get; set; } = [];
}

/// <summary>çıkış: asistanın cevabı.</summary>
public record AsistanCevabiDto(string Cevap);


/// <summary>ÇIKIŞ DTO'su: hizmet raporundaki bir satır.</summary>
public record HizmetRaporuDto(
    int HizmetId,
    string Hizmet,
    string Klinik,
    int RandevuSayisi,       // reddedilen ve iptal edilenler hariç
    int TamamlananSayisi,    // muayenesi yapılmış olanlar
    decimal Ciro);           // yalnızca tamamlananların ücret toplamı