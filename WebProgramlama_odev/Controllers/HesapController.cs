using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Controllers;

/// <summary>
/// Giriş, kayıt ve çıkış işlemleri.
/// UserManager   → kullanıcı oluşturma, rol ekleme (şifreyi hash'ler)
/// SignInManager → giriş/çıkış (tarayıcıya kimlik çerezi yazar)
/// İkisini de DI (bağımlılık enjeksiyonu) kurucu metot üzerinden verir.
/// </summary>
public class HesapController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public HesapController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ---------------------------------------------------------------
    // GİRİŞ
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        // Zaten giriş yapmışsa formu tekrar gösterme
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new GirisVM { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]   // sahte (başka siteden gönderilen) form isteklerini engeller
    public async Task<IActionResult> Giris(GirisVM vm)
    {
        if (!ModelState.IsValid)     // sunucu tarafı doğrulama
            return View(vm);

        // UserName = Email olarak kaydettiğimiz için e-postayla giriş yapılıyor
        var sonuc = await _signInManager.PasswordSignInAsync(
            vm.Email, vm.Sifre, vm.BeniHatirla, lockoutOnFailure: false);

        if (sonuc.Succeeded)
        {
            // Açık yönlendirme (open redirect) koruması: yalnızca kendi sitemizin adreslerine dön
            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            return RedirectToAction("Index", "Home");
        }

        // Hangisinin yanlış olduğunu söylemiyoruz (güvenlik: e-posta var mı yok mu belli olmasın)
        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(vm);
    }

    // ---------------------------------------------------------------
    // KAYIT
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new KayitVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var kullanici = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            AdSoyad = vm.AdSoyad.Trim(),
            PhoneNumber = vm.Telefon
        };

        var sonuc = await _userManager.CreateAsync(kullanici, vm.Sifre);

        if (sonuc.Succeeded)
        {
            // Kayıt olan HERKES "Uye" rolü alır. Veteriner ve Admin hesaplarını yalnızca admin oluşturur.
            await _userManager.AddToRoleAsync(kullanici, SeedData.RolUye);
            await _signInManager.SignInAsync(kullanici, isPersistent: false);

            TempData["Basari"] = $"Hoş geldiniz {kullanici.AdSoyad}! Kaydınız oluşturuldu.";
            return RedirectToAction("Index", "Home");
        }

        // Identity'nin hatalarını Türkçeleştirip forma ekle
        foreach (var hata in sonuc.Errors)
        {
            var mesaj = hata.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresi zaten kayıtlı.",
                "InvalidEmail" => "Geçersiz e-posta adresi.",
                "PasswordTooShort" => "Şifre çok kısa.",
                _ => hata.Description
            };
            if (!ModelState.Values.SelectMany(v => v.Errors).Any(e => e.ErrorMessage == mesaj))
                ModelState.AddModelError(string.Empty, mesaj);
        }
        return View(vm);
    }

    // ---------------------------------------------------------------
    // ÇIKIŞ: yalnızca POST (bir bağlantıya tıklatılarak kullanıcının oturumu kapatılamasın)
    // ---------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------------------------------------------------------------
    // ERİŞİM ENGELLENDİ: giriş yapmış ama yetkisi olmayan kullanıcı (ör. Üye → Admin sayfası)
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult ErisimEngellendi() => View();
}