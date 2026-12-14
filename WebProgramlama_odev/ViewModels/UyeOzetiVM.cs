using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

/// <summary>Admin üye listesindeki bir satır.</summary>
public record UyeOzeti(string Id, string AdSoyad, string Email, string? Telefon,
                       int HayvanSayisi, int RandevuSayisi, DateTime? SonRandevu);

/// <summary>Admin: bir üyenin ayrıntısı (yalnızca okuma).</summary>
public class UyeDetayVM
{
    public ApplicationUser Uye { get; set; } = null!;
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
