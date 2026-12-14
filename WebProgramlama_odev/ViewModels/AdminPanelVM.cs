using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

/// <summary>Kliniğe göre özet satırı.</summary>
public record KlinikOzeti(int Id, string Ad, int HekimSayisi, int HizmetSayisi, int YaklasanRandevu, int Bekleyen);

/// <summary>Admin paneli için gereken her şey.</summary>
public class AdminPanelVM
{
    public int BugunRandevu { get; set; }
    public int Bekleyen { get; set; }
    public int HekimSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int TamamlananBuAy { get; set; }

    public List<KlinikOzeti> Klinikler { get; set; } = [];
    public List<Randevu> SonRandevular { get; set; } = [];   // en son oluşturulan randevular
}
