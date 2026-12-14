using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    // Sahiplik: yetki kontrolünün (IDOR) dayanağı bu alan.
    public string SahipId { get; set; } = "";
    public ApplicationUser? Sahip { get; set; }

    public string Ad { get; set; } = "";
    public HayvanTuru Tur { get; set; }
    public string? Irk { get; set; }
    public DateTime DogumTarihi { get; set; }
    public double Kilo { get; set; }
    public string? FotografYolu { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}