using System.ComponentModel.DataAnnotations;

namespace WebProgramlama_odev.Models.Enums;

public enum HayvanTuru
{
    [Display(Name = "Kedi")] Kedi = 0,
    [Display(Name = "Köpek")] Kopek = 1,
    [Display(Name = "Kuş")] Kus = 2,
    [Display(Name = "Tavşan")] Tavsan = 3,
    [Display(Name = "Kemirgen")] Kemirgen = 4,
    [Display(Name = "Sürüngen")] Surungen = 5,
    [Display(Name = "Diğer")] Diger = 6
}