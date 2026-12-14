using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Services;

/// <summary>
/// Projedeki bütün randevu listelerinin ortak sırası (hekim, admin, üye detayı, hasta geçmişi):
///   1) Onay Bekliyor   → randevu tarihine göre, en yakın üstte
///   2) Onaylandı       → randevu tarihine göre, en yakın üstte
///   3) Geçmiş / bitmiş olanlar (tamamlanan, iptal, ret) → durumdan bağımsız,
///      randevu tarihine göre en yeni üstte, en eski en altta
/// Tek yerde tanımlı olduğu için her ekran aynı davranır.
/// Koşullu ifadeler SQL'e CASE WHEN olarak çevrilir; sıralama veritabanında yapılır.
/// </summary>
public static class RandevuSiralama
{
    public static IQueryable<Randevu> OnceIslemBekleyenler(this IQueryable<Randevu> sorgu) =>
        sorgu.OrderBy(r => r.Durum == RandevuDurumu.Bekliyor ? 0
                         : r.Durum == RandevuDurumu.Onaylandi ? 1 : 2)
             // Bitmiş grupta randevu tarihi (yeni üstte); diğer gruplarda sabit değer, etkisiz
             .ThenByDescending(r => r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi
                                    ? DateTime.MinValue : r.BaslangicZamani)
             .ThenBy(r => r.BaslangicZamani);
}
