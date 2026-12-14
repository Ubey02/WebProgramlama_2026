using System.ComponentModel.DataAnnotations;

namespace WebProgramlama_odev.ViewModels;

/// <summary>
/// Kayıt formu. Formda rol alanı yok: kullanıcı kendine "Admin" rolü veremesin (over-posting koruması).
/// Rolü controller verir, her zaman "Uye".
/// </summary>
public class KayitVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    // [Compare] iki alanın aynı olmasını ister. İstemci tarafında da (tarayıcıda) çalışır.
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre (Tekrar)")]
    public string SifreTekrar { get; set; } = "";
}