using System.ComponentModel.DataAnnotations;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

public class AsiFormVM : IValidatableObject
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime? YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    // İki alana birden bakan kurallar (hocanın IValidatableObject örneği)
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (YapildigiTarih.HasValue && YapildigiTarih.Value.Date > DateTime.Today)
            yield return new ValidationResult("Yapıldığı tarih ileri bir tarih olamaz.", [nameof(YapildigiTarih)]);

        if (YapildigiTarih.HasValue && SonrakiDozTarihi.HasValue && SonrakiDozTarihi <= YapildigiTarih)
            yield return new ValidationResult("Sonraki doz, yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
    }

    public AsiKaydi EntityyeCevir() => new()
    {
        Id = Id,
        EvcilHayvanId = EvcilHayvanId,
        AsiAdi = AsiAdi,
        YapildigiTarih = YapildigiTarih!.Value.Date,
        SonrakiDozTarihi = SonrakiDozTarihi?.Date,
        Notlar = Notlar
    };

    public static AsiFormVM EntitydenOlustur(AsiKaydi a) => new()
    {
        Id = a.Id,
        EvcilHayvanId = a.EvcilHayvanId,
        AsiAdi = a.AsiAdi,
        YapildigiTarih = a.YapildigiTarih,
        SonrakiDozTarihi = a.SonrakiDozTarihi,
        Notlar = a.Notlar
    };
}