using System.ComponentModel.DataAnnotations;

namespace WebProgramlama_odev.ViewModels;

/// <summary>
/// Giriş formunun alanları. Doğrulama kuralları entity'de değil burada (hocanın Hafta 4-6 kuralı).
/// </summary>
public class GirisVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]           // input type="password" üretir (yazılanlar gizlenir)
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    // Giriş gerektiren bir sayfadan yönlendirildiyse, girişten sonra oraya geri döneriz.
    public string? ReturnUrl { get; set; }
}