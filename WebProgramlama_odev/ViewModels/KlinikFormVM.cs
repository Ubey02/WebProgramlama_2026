using System.ComponentModel.DataAnnotations;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

/// <summary>Formdaki bir günün satırı: açık mı, açılış ve kapanış saati.</summary>
public class CalismaGunuVM
{
    public DayOfWeek Gun { get; set; }
    public bool Acik { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Acilis { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Kapanis { get; set; }
}

/// <summary>Klinik ekleme/düzenleme formu: bilgiler ve haftalık çalışma saatleri birlikte.</summary>
public class KlinikFormVM : IValidatableObject
{
    // Formda gösterilecek gün sırası: Pazartesi → Pazar
    public static readonly DayOfWeek[] GunSirasi =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(250, MinimumLength = 5, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [RegularExpression(@"^[0-9 ()+\-]{7,20}$", ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = "";

    public List<CalismaGunuVM> Gunler { get; set; } = [];

    // Açık işaretlenen her gün için iki saat de dolu ve açılış < kapanış olmalı
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        for (var i = 0; i < Gunler.Count; i++)
        {
            var g = Gunler[i];
            if (!g.Acik) continue;
            var ad = WebProgramlama_odev.Services.KlinikService.GunAdi(g.Gun);
            if (string.IsNullOrEmpty(g.Acilis) || string.IsNullOrEmpty(g.Kapanis))
                yield return new ValidationResult($"{ad}: açılış ve kapanış saatini girin.", [$"Gunler[{i}].Acilis"]);
            else if (string.CompareOrdinal(g.Acilis, g.Kapanis) >= 0)
                yield return new ValidationResult($"{ad}: açılış saati kapanıştan önce olmalıdır.", [$"Gunler[{i}].Acilis"]);
        }
        if (!Gunler.Any(g => g.Acik))
            yield return new ValidationResult("Klinik en az bir gün açık olmalıdır.", [""]);
    }

    public Klinik EntityyeCevir() => new() { Id = Id, Ad = Ad, Adres = Adres, Telefon = Telefon };

    public List<KlinikCalismaSaati> SaatleriCevir() =>
        Gunler.Where(g => g.Acik)
              .Select(g => new KlinikCalismaSaati
              {
                  Gun = g.Gun,
                  Acilis = TimeSpan.Parse(g.Acilis!),
                  Kapanis = TimeSpan.Parse(g.Kapanis!)
              })
              .ToList();

    // Yeni klinik için varsayılan: hafta içi 09:00-18:00, cumartesi 10:00-14:00, pazar kapalı
    public static KlinikFormVM Bos() => new()
    {
        Gunler = GunSirasi.Select(g => new CalismaGunuVM
        {
            Gun = g,
            Acik = g != DayOfWeek.Sunday,
            Acilis = g == DayOfWeek.Saturday ? "10:00" : "09:00",
            Kapanis = g == DayOfWeek.Saturday ? "14:00" : "18:00"
        }).ToList()
    };

    public static KlinikFormVM EntitydenOlustur(Klinik k) => new()
    {
        Id = k.Id,
        Ad = k.Ad,
        Adres = k.Adres,
        Telefon = k.Telefon,
        Gunler = GunSirasi.Select(g =>
        {
            var s = k.CalismaSaatleri.FirstOrDefault(x => x.Gun == g);
            return new CalismaGunuVM
            {
                Gun = g,
                Acik = s is not null,
                Acilis = s?.Acilis.ToString(@"hh\:mm") ?? "09:00",
                Kapanis = s?.Kapanis.ToString(@"hh\:mm") ?? "18:00"
            };
        }).ToList()
    };
}
