using System.Security.Claims;

namespace WebProgramlama_odev.Services;

/// <summary>
/// Extension method (uzantı metodu): var olan bir sınıfa, onu değiştirmeden yeni metot "ekler".
/// Hocanın SessionUzantilari.cs'teki yöntemi.
///
/// ClaimsPrincipal = giriş yapmış kullanıcının kimlik bilgisi.
/// Controller'da "User" bu türdendir.
/// Claim (iddia) = kimlik kartındaki her satır: Id, e-posta, roller ...
///
/// Kullanım:  var kullaniciId = User.KullaniciId();
/// </summary>
public static class KullaniciUzantilari
{
    public static string KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Kullanıcı kimliği bulunamadı (giriş yapılmamış).");

    public static bool AdminMi(this ClaimsPrincipal kullanici) =>
        kullanici.IsInRole(Data.SeedData.RolAdmin);

    public static bool VeterinerMi(this ClaimsPrincipal kullanici) =>
        kullanici.IsInRole(Data.SeedData.RolVeteriner);
}