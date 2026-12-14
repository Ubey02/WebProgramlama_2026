namespace WebProgramlama_odev.Models.Entities;

// Hekimin haftalık çalışma aralığı. Ör: Pazartesi 09:00-12:00 ve 13:00-17:00 (iki satır).
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeSpan Baslangic { get; set; }
    public TimeSpan Bitis { get; set; }
}