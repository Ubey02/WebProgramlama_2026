using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

public interface IHizmetService
{
    // klinikId verilirse yalnızca o kliniğin hizmetleri
    Task<List<Hizmet>> ListeleAsync(int? klinikId = null);
    Task<Hizmet?> GetirAsync(int id);
    Task<ServisSonucu<Hizmet>> EkleAsync(Hizmet hizmet);
    Task<ServisSonucu> GuncelleAsync(Hizmet hizmet);
    Task<ServisSonucu> SilAsync(int id);
}