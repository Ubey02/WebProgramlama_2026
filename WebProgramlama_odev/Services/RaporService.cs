using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Dtos;
using WebProgramlama_odev.Models.Enums;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.Services;

public class RaporService : IRaporService
{
    private readonly ApplicationDbContext _db;

    public RaporService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<HizmetRaporuDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis, int? klinikId)
    {
        // 1) Sorguyu parça parça kur (IQueryable: henüz veritabanına gidilmedi)
        var sorgu = _db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);

        // 2) Filtreler: yalnızca değer verildiyse eklenir
        if (baslangic.HasValue)
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangic.Value.Date);

        if (bitis.HasValue)   // bitiş günü de dahil: ertesi günün 00:00'ından öncesi
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));

        if (klinikId.HasValue)
            sorgu = sorgu.Where(r => r.Hizmet!.KlinikId == klinikId.Value);

        // 3) GroupBy: aynı hizmetin randevularını bir grupta topla,
        //    her grup için sayı ve toplam hesapla → tek SQL sorgusu (GROUP BY)
        //    Sıralama DTO'ya çevirmeden ÖNCE, grup üzerinde yapılır (SQL'de ORDER BY olabilsin diye)
        return await sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad, Klinik = r.Hizmet.Klinik!.Ad })
            .OrderByDescending(g => g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0))  // en çok kazandıran üstte
            .ThenByDescending(g => g.Count())
            .Select(g => new HizmetRaporuDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Key.Klinik,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0)))   // yalnızca tamamlananların ücreti
            .ToListAsync();
    }
}