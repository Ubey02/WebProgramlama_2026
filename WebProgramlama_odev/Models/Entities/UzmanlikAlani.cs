namespace WebProgramlama_odev.Models.Entities;

public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    public List<VeterinerUzmanlik> VeterinerUzmanliklari { get; set; } = [];
}