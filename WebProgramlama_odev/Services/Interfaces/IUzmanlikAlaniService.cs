using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

public interface IUzmanlikAlaniService
{
    Task<List<UzmanlikAlani>> ListeleAsync();
    Task<UzmanlikAlani?> GetirAsync(int id);
    Task<ServisSonucu<UzmanlikAlani>> EkleAsync(string ad);
    Task<ServisSonucu> GuncelleAsync(int id, string ad);
    Task<ServisSonucu> SilAsync(int id);
}