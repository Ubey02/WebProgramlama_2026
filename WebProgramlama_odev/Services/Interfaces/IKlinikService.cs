using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

public interface IKlinikService
{
    Task<List<Klinik>> ListeleAsync();
    Task<Klinik?> GetirAsync(int id);                       // çalışma saatleriyle birlikte
    Task<ServisSonucu<Klinik>> EkleAsync(Klinik klinik);
    Task<ServisSonucu> GuncelleAsync(Klinik klinik);
    Task<ServisSonucu> SilAsync(int id);

    // Haftalık saatleri toptan kaydeder (eskiler silinir, yenileri yazılır).
    Task<ServisSonucu> CalismaSaatleriniKaydetAsync(int klinikId, List<KlinikCalismaSaati> saatler);

    // Randevu servisi kullanacak: klinik o gün açık mı, açıksa saatleri ne?
    Task<KlinikCalismaSaati?> CalismaSaatiGetirAsync(int klinikId, DayOfWeek gun);
}