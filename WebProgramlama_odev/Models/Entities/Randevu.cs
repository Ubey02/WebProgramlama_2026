using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Models.Entities;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }        // Baslangic + SureDakika; çakışma hesabı bununla yapılır

    // Randevu anındaki değerlerin kopyası: hizmetin fiyatı sonradan değişse de
    // eski randevuların ücreti bozulmaz.
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    public string? SahipNotu { get; set; }
    public string? RedNedeni { get; set; }       // ret ya da otomatik iptal nedeni
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Bire-bir: tamamlanan randevunun muayene notu.
    public MuayeneNotu? MuayeneNotu { get; set; }
}