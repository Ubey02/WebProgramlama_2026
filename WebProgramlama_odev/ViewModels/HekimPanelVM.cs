using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.ViewModels;

/// <summary>Hekim paneli (ana sayfa) için gereken her şey tek pakette.</summary>
public class HekimPanelVM
{
    public Veteriner Hekim { get; set; } = null!;
    public HekimSayaclari Sayaclar { get; set; } = null!;

    public List<Randevu> Bekleyenler { get; set; } = [];      // onay bekleyenler (en yakın 5)
    public List<Randevu> BugunProgrami { get; set; } = [];    // bugünkü randevular
    public List<Randevu> Yaklasanlar { get; set; } = [];      // sonraki onaylı randevular (en yakın 5)
}