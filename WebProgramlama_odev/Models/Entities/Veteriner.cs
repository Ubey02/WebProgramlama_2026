namespace WebProgramlama_odev.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    // Hekim sisteme giriş yapabilsin diye Identity kullanıcısına bağlı.
    public string KullaniciId { get; set; } = "";
    public ApplicationUser? Kullanici { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string Unvan { get; set; } = "Vet. Hekim";
    public string? Biyografi { get; set; }

    public List<VeterinerUzmanlik> Uzmanliklar { get; set; } = [];
    public List<VeterinerHizmet> Hizmetler { get; set; } = [];
    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}