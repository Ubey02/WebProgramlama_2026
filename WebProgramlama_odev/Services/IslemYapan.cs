using System.Security.Claims;

namespace WebProgramlama_odev.Services;

/// <summary>
/// İşlemi YAPAN kişi: Id + rol bilgisi.
/// Controller'da giriş çerezinden üretilir; servis yalnızca bu bilgiyle karar verir.
///
/// record: yalnızca veri taşıyan, kısa yazılan sınıf türü.
/// </summary>
public record IslemYapan(string KullaniciId, bool Admin = false, bool Veteriner = false)
{
    // Controller'da kullanım:  var ben = IslemYapan.Kimden(User);
    public static IslemYapan Kimden(ClaimsPrincipal kullanici) =>
        new(kullanici.KullaniciId(), kullanici.AdminMi(), kullanici.VeterinerMi());
}