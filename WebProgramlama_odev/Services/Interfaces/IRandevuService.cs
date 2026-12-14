using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Services.Interfaces;

/// <summary>Randevu oluşturma isteği (randevu formundan gelen bilgiler).</summary>
public class RandevuIstegi
{
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }
    public string? SahipNotu { get; set; }
}

/// <summary>Bir hekimin o gün için boş başlangıç saatleri.</summary>
public record HekimUygunSaatleri(Veteriner Veteriner, List<DateTime> Saatler, List<DateTime> DoluSaatler);

/// <summary>Hekim panelindeki sayaçlar.</summary>
public record HekimSayaclari(int Bugun, int Bekleyen, int Yaklasan7Gun, int Tamamlanan);

public interface IRandevuService
{
    // --- Uygunluk ---
    // O gün, o hizmet için boş saati olan hekimler ve saatleri
    Task<ServisSonucu<List<HekimUygunSaatleri>>> UygunSaatlerAsync(int hizmetId, DateTime tarih, int? veterinerId = null);

    // Randevu alınabilir mi? Değilse nedenini açıklar (formdaki uyarı)
    Task<ServisSonucu> UygunlukKontrolAsync(RandevuIstegi istek, IslemYapan kim);

    // --- Oluşturma ---
    Task<ServisSonucu<Randevu>> OlusturAsync(RandevuIstegi istek, IslemYapan kim);

    // --- Listeleme ---
    Task<List<Randevu>> RandevularimAsync(string sahipId);                                       // Üye
    Task<List<Randevu>> HekimRandevulariAsync(string hekimKullaniciId, RandevuDurumu? durum = null,
                                  DateTime? baslangic = null, DateTime? bitis = null);  // Veteriner
    Task<HekimSayaclari> HekimSayaclariAsync(string hekimKullaniciId);                              // Hekim paneli
    Task<List<Randevu>> TumuAsync(RandevuDurumu? durum = null, int? veterinerId = null,
                                  DateTime? baslangic = null, DateTime? bitis = null, int? klinikId = null);            // Admin
    Task<Randevu?> GetirAsync(int id, IslemYapan kim);
    // Hayvanın tüm randevuları ve muayene notları (erişimi yoksa null)
    Task<List<Randevu>?> HayvanGecmisiAsync(int hayvanId, IslemYapan kim);

    // --- Durum değişiklikleri ---
    Task<ServisSonucu> OnaylaAsync(int id, IslemYapan kim);
    Task<ServisSonucu> ReddetAsync(int id, string neden, IslemYapan kim);
    Task<ServisSonucu> IptalEtAsync(int id, IslemYapan kim);
    // Onaylanmadan saati gelen ve süresi içinde muayene edilmeyen randevuları otomatik iptal eder; kaç tane olduğunu döner
    Task<int> SuresiGecenleriIptalEtAsync();

    Task<ServisSonucu> MuayeneNotuKaydetAsync(int randevuId, MuayeneNotu not, IslemYapan kim);
}