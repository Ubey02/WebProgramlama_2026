using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

/// <summary>
/// Randevu Al formu. VeterinerId ve Saat, kullanıcı bir saat düğmesine tıklayınca
/// JavaScript tarafından gizli alanlara yazılır.
/// </summary>
public class RandevuFormVM : IValidatableObject
{
    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "{0} seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Lütfen listeden bir saat seçin.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Lütfen listeden bir saat seçin.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Geçersiz saat.")]   // 00:00–23:59; "25:99" gibi değerler reddedilir
    public string? Saat { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekime notunuz")]
    public string? SahipNotu { get; set; }

    // Açılır listeler (formdan gelmez, controller doldurur)
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Klinikler { get; set; } = [];
    // Hizmetleri tam nesne olarak tutuyoruz: her seçeneğe kliniğini yazacağız (data-klinik)
    public List<Hizmet> HizmetListesi { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Tarih.HasValue && Tarih.Value.Date < DateTime.Today)
            yield return new ValidationResult("Geçmiş bir tarih seçilemez.", [nameof(Tarih)]);
    }

    // Tarih + "14:30" → 14.12.2026 14:30
    public DateTime BaslangicZamani() =>
        Tarih!.Value.Date + TimeSpan.ParseExact(Saat!, @"hh\:mm", CultureInfo.InvariantCulture);
}