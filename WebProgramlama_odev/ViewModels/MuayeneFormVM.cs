using System.ComponentModel.DataAnnotations;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

public class MuayeneFormVM
{
    public int RandevuId { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Şikâyet")]
    public string? Sikayet { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(500, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Tanı")]
    public string Tani { get; set; } = "";

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekim notu")]
    public string? Not { get; set; }

    public MuayeneNotu EntityyeCevir() => new()
    {
        Sikayet = Sikayet,
        Tani = Tani,
        Tedavi = Tedavi,
        Not = Not
    };

    public static MuayeneFormVM EntitydenOlustur(int randevuId, MuayeneNotu n) => new()
    {
        RandevuId = randevuId,
        Sikayet = n.Sikayet,
        Tani = n.Tani,
        Tedavi = n.Tedavi,
        Not = n.Not
    };
}
