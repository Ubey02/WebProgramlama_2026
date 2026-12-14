namespace WebProgramlama_odev.Models.Entities;

public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    public string? Sikayet { get; set; }
    public string Tani { get; set; } = "";
    public string? Tedavi { get; set; }
    public string? Not { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}