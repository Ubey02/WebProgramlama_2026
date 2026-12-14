namespace WebProgramlama_odev.Models.Entities;

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string Ad { get; set; } = "";
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }      // hassasiyeti (18,2) DbContext'te vereceğiz

    public List<VeterinerHizmet> VeterinerHizmetleri { get; set; } = [];
}