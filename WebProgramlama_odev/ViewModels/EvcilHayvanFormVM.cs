using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Models.Enums;

namespace WebProgramlama_odev.ViewModels;

/// <summary>
/// Hayvan ekleme VE düzenleme formu (ikisi aynı alanları kullanıyor).
/// SahipId YOK: sahibi her zaman giriş yapan kullanıcı (over-posting koruması).
/// </summary>
public class EvcilHayvanFormVM : IValidatableObject
{
    public int Id { get; set; }          // 0 → yeni kayıt, 0'dan büyük → düzenleme

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "{0} {2} ile {1} karakter arasında olmalıdır.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "{0} seçiniz.")]
    [Display(Name = "Türü")]
    public HayvanTuru? Tur { get; set; }

    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    // Hocanın kuralı: nullable + [Required]. Boş kutu null bağlanır, bizim mesajımız görünür.
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(0.01, 200, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double? Kilo { get; set; }

    // IFormFile: formdan gelen dosya
    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    // Düzenlemede mevcut fotoğrafı göstermek için (formdan değil, bizden gelir)
    public string? MevcutFotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DogumTarihi.HasValue && DogumTarihi.Value.Date > DateTime.Today)
            yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", [nameof(DogumTarihi)]);
    }

    // --- Dönüştürmeler: VM ↔ Entity ---

    public EvcilHayvan EntityyeCevir(string? fotografYolu) => new()
    {
        Id = Id,
        Ad = Ad,
        Tur = Tur!.Value,
        Irk = Irk,
        DogumTarihi = DogumTarihi!.Value.Date,
        Kilo = Kilo!.Value,
        FotografYolu = fotografYolu
    };

    public static EvcilHayvanFormVM EntitydenOlustur(EvcilHayvan h) => new()
    {
        Id = h.Id,
        Ad = h.Ad,
        Tur = h.Tur,
        Irk = h.Irk,
        DogumTarihi = h.DogumTarihi,
        Kilo = h.Kilo,
        MevcutFotografYolu = h.FotografYolu
    };
}