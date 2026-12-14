using System.ComponentModel.DataAnnotations;

namespace WebProgramlama_odev.Models.Enums;

// [Display] doğrulama değildir; yalnızca açılır listede görünen adı belirler.
public enum RandevuDurumu
{
    [Display(Name = "Onay Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}