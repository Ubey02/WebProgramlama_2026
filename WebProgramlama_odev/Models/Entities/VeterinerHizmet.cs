namespace WebProgramlama_odev.Models.Entities;

// Çoka-çok ara tablo: hekim hangi hizmetleri verebiliyor.
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}