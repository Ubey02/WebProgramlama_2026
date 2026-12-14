namespace WebProgramlama_odev.Models.Entities;

public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Telefon { get; set; } = "";

    public List<KlinikCalismaSaati> CalismaSaatleri { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Veterinerler { get; set; } = [];
}