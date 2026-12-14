using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class UzmanlikAlaniService : IUzmanlikAlaniService
{
    private readonly ApplicationDbContext _db;

    public UzmanlikAlaniService(ApplicationDbContext db) => _db = db;

    public Task<List<UzmanlikAlani>> ListeleAsync() =>
        _db.UzmanlikAlanlari
           .Include(u => u.VeterinerUzmanliklari)   // listede "kaç hekim" sayısını göstermek için
           .OrderBy(u => u.Ad)
           .ToListAsync();

    public Task<UzmanlikAlani?> GetirAsync(int id) =>
        _db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Id == id);

    public async Task<ServisSonucu<UzmanlikAlani>> EkleAsync(string ad)
    {
        ad = (ad ?? "").Trim();
        if (ad.Length is < 2 or > 100)   // veritabanı sütunu 100 karakter
            return ServisSonucu<UzmanlikAlani>.Hata("Uzmanlık adı 2 ile 100 karakter arasında olmalıdır.");

        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == ad))
            return ServisSonucu<UzmanlikAlani>.Hata($"'{ad}' zaten kayıtlı.", HataTuru.Cakisma);

        var uzmanlik = new UzmanlikAlani { Ad = ad };
        _db.UzmanlikAlanlari.Add(uzmanlik);
        await _db.SaveChangesAsync();

        return ServisSonucu<UzmanlikAlani>.Tamam(uzmanlik, $"'{ad}' eklendi.");
    }

    public async Task<ServisSonucu> GuncelleAsync(int id, string ad)
    {
        var uzmanlik = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return ServisSonucu.Bulunamadi("Uzmanlık alanı bulunamadı.");

        ad = (ad ?? "").Trim();
        if (ad.Length is < 2 or > 100)
            return ServisSonucu.Hata("Uzmanlık adı 2 ile 100 karakter arasında olmalıdır.");

        // Kendisi hariç aynı adda başka kayıt var mı?
        if (await _db.UzmanlikAlanlari.AnyAsync(u => u.Ad == ad && u.Id != id))
            return ServisSonucu.Hata($"'{ad}' zaten kayıtlı.", HataTuru.Cakisma);

        uzmanlik.Ad = ad;                 // EF Core nesneyi izliyor (change tracking),
        await _db.SaveChangesAsync();     // SaveChanges yalnızca değişen sütunu UPDATE eder
        return ServisSonucu.Tamam("Uzmanlık alanı güncellendi.");
    }

    public async Task<ServisSonucu> SilAsync(int id)
    {
        var uzmanlik = await _db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return ServisSonucu.Bulunamadi("Uzmanlık alanı bulunamadı.");

        // İş kuralı: hekime atanmış uzmanlık sessizce silinmesin
        var hekimSayisi = await _db.VeterinerUzmanliklari.CountAsync(vu => vu.UzmanlikAlaniId == id);
        if (hekimSayisi > 0)
            return ServisSonucu.Hata(
                $"Bu uzmanlık {hekimSayisi} hekime atanmış. Önce hekimlerden kaldırın.", HataTuru.Cakisma);

        _db.UzmanlikAlanlari.Remove(uzmanlik);
        await _db.SaveChangesAsync();
        return ServisSonucu.Tamam($"'{uzmanlik.Ad}' silindi.");
    }
}