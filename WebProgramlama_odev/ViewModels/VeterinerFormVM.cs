using System.ComponentModel.DataAnnotations;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services.Interfaces;

namespace WebProgramlama_odev.ViewModels;

/// <summary>Admin: hekim ekleme/düzenleme formu (giriş hesabı + hekim bilgileri).</summary>
public class VeterinerFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta (giriş adı)")]
    public string Email { get; set; } = "";

    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Vet. Hekim";

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];

    // Formdaki seçenekler (controller doldurur)
    public List<Klinik> Klinikler { get; set; } = [];
    public List<UzmanlikAlani> Uzmanliklar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id == 0 && string.IsNullOrWhiteSpace(Sifre))
            yield return new ValidationResult("Yeni hekim için şifre zorunludur.", [nameof(Sifre)]);
        if (HizmetIdleri.Count == 0)
            yield return new ValidationResult("Hekimin verdiği en az bir hizmeti seçin.", [nameof(HizmetIdleri)]);
    }

    public VeterinerBilgisi BilgiyeCevir() => new()
    {
        AdSoyad = AdSoyad,
        Email = Email,
        Sifre = Sifre,
        KlinikId = KlinikId,
        Unvan = Unvan,
        Biyografi = string.IsNullOrWhiteSpace(Biyografi) ? null : Biyografi.Trim(),
        UzmanlikIdleri = UzmanlikIdleri,
        HizmetIdleri = HizmetIdleri
    };

    public static VeterinerFormVM EntitydenOlustur(Veteriner v) => new()
    {
        Id = v.Id,
        AdSoyad = v.Kullanici?.AdSoyad ?? "",
        Email = v.Kullanici?.Email ?? "",
        KlinikId = v.KlinikId,
        Unvan = v.Unvan,
        Biyografi = v.Biyografi,
        UzmanlikIdleri = v.Uzmanliklar.Select(u => u.UzmanlikAlaniId).ToList(),
        HizmetIdleri = v.Hizmetler.Select(h => h.HizmetId).ToList()
    };
}

/// <summary>Müsaitlik formu: her gün için tek aralık (klinik açık günler).</summary>
public class MusaitlikFormVM
{
    public int VeterinerId { get; set; }
    public string HekimAd { get; set; } = "";
    public string KlinikAd { get; set; } = "";
    public List<MusaitlikGunuVM> Gunler { get; set; } = [];
}

public class MusaitlikGunuVM
{
    public DayOfWeek Gun { get; set; }
    public bool Calisiyor { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Baslangic { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Bitis { get; set; }

    // İsteğe bağlı ikinci aralık (ör. öğle arasından sonra 13:00-17:00)
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Baslangic2 { get; set; }

    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    public string? Bitis2 { get; set; }

    public string? KlinikSaati { get; set; }    // bilgi amaçlı: "09:00-18:00"
}
