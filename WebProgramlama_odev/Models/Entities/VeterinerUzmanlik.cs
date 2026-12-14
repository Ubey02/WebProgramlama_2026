namespace WebProgramlama_odev.Models.Entities;

// Çoka-çok ara tablo: bir hekimin birden çok uzmanlığı, bir uzmanlığın birden çok hekimi.
// Birleşik anahtarı (VeterinerId + UzmanlikAlaniId) DbContext'te tanımlayacağız.
public class VeterinerUzmanlik
{
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int UzmanlikAlaniId { get; set; }
    public UzmanlikAlani? UzmanlikAlani { get; set; }
}