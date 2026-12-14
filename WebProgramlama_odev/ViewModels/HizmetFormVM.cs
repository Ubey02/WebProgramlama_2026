using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.ViewModels;

public class HizmetFormVM
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = "";

    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; } = 30;

    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "{0} 0 ile {2} arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Formdaki klinik listesi (yalnızca eklemede seçilebilir)
    public List<SelectListItem> Klinikler { get; set; } = [];

    public Hizmet EntityyeCevir() => new()
    {
        Id = Id, KlinikId = KlinikId, Ad = Ad, Aciklama = Aciklama, SureDakika = SureDakika, Ucret = Ucret
    };

    public static HizmetFormVM EntitydenOlustur(Hizmet h) => new()
    {
        Id = h.Id, KlinikId = h.KlinikId, Ad = h.Ad, Aciklama = h.Aciklama, SureDakika = h.SureDakika, Ucret = h.Ucret
    };
}
