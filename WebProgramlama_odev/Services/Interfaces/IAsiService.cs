using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

/// <summary>
/// Aşı takvimi: hayvan kartı, hekim hasta kartı ve muayene ekranı bunu kullanır.
/// </summary>
public record AsiTakvimi(
    EvcilHayvan Hayvan,
    List<AsiKaydi> Gecmis,      // yapılmış tüm aşılar (yeniden eskiye)
    List<AsiKaydi> Yaklasan,    // sonraki dozu bugün veya sonrasında olanlar (yakından uzağa)
    List<AsiKaydi> Geciken);    // sonraki doz tarihi geçmiş olanlar

public interface IAsiService
{
    Task<ServisSonucu<AsiTakvimi>> TakvimAsync(int hayvanId, IslemYapan kim);
    Task<AsiKaydi?> GetirAsync(int id, IslemYapan kim);
    Task<ServisSonucu<AsiKaydi>> EkleAsync(AsiKaydi asi, IslemYapan kim);
    Task<ServisSonucu> GuncelleAsync(AsiKaydi asi, IslemYapan kim);
    Task<ServisSonucu> SilAsync(int id, IslemYapan kim);
}