using WebProgramlama_odev.Models.Dtos;

namespace WebProgramlama_odev.Services.Interfaces;

/// <summary>Raporlar: veritabanındaki randevulardan LINQ ile özet çıkarır.</summary>
public interface IRaporService
{
    // Hizmet türüne göre randevu sayısı ve ciro.
    // Üç filtre de isteğe bağlı: verilmeyen filtre uygulanmaz.
    Task<List<HizmetRaporuDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis, int? klinikId);
}