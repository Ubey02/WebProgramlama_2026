using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

/// <summary>
/// Hekim ekleme/güncelleme için gereken bilgiler (giriş hesabı + hekim kaydı birlikte).
/// </summary>
public class VeterinerBilgisi
{
    public string AdSoyad { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Sifre { get; set; }               // yalnızca eklemede zorunlu
    public int KlinikId { get; set; }
    public string Unvan { get; set; } = "Vet. Hekim";
    public string? Biyografi { get; set; }
    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];
}

public interface IVeterinerService
{
    // LINQ ile filtreleme: Hekimlerimiz sayfasındaki klinik / uzmanlık filtreleri
    Task<List<Veteriner>> ListeleAsync(int? uzmanlikId = null, int? hizmetId = null, int? klinikId = null);
    Task<Veteriner?> GetirAsync(int id);
    Task<Veteriner?> KullaniciIdIleGetirAsync(string kullaniciId);   // hekim panelinde "ben kimim?"

    Task<ServisSonucu<Veteriner>> OlusturAsync(VeterinerBilgisi bilgi);
    Task<ServisSonucu> GuncelleAsync(int id, VeterinerBilgisi bilgi);
    Task<ServisSonucu> SilAsync(int id);

    Task<ServisSonucu> MusaitlikleriKaydetAsync(int veterinerId, List<VeterinerMusaitlik> musaitlikler);
}