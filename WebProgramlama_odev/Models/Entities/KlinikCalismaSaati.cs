namespace WebProgramlama_odev.Models.Entities;

public class KlinikCalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public DayOfWeek Gun { get; set; }      // Pazar=0, Pazartesi=1 ...
    public TimeSpan Acilis { get; set; }    // SQL Server'da "time" sütunu
    public TimeSpan Kapanis { get; set; }
}