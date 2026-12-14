using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Controllers;

/// <summary>
/// Üyenin kendi hayvanları. Ekleme/düzenleme/silme yalnızca "Uye" rolüne açık.
/// Detay sayfasını hekim (randevusu olan hayvan) ve admin de görebilir; aşıyı oradan girerler.
/// Kimin neyi görebileceği serviste kontrol edilir.
/// </summary>
[Authorize]   // giriş şart; rol şartı aşağıda her action'da ayrı
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IAsiService _asiService;
    private readonly IFotografService _fotografService;
    private readonly IRandevuService _randevuService;

    public EvcilHayvanController(IEvcilHayvanService hayvanService, IAsiService asiService,
                                 IFotografService fotografService, IRandevuService randevuService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _asiService = asiService;
        _fotografService = fotografService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // GET /EvcilHayvan
    [Authorize(Roles = SeedData.RolUye)]
    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _hayvanService.HayvanlarimAsync(User.KullaniciId());
        return View(hayvanlar);
    }

    // GET /EvcilHayvan/Detay/5
    // Sınıfta rol şartı yok, yalnızca giriş şartı var: hekim ve admin de bu sayfayı açabilir.
    // Kimin hangi hayvanı göreceğini servis (ErisimVarMiAsync) belirler:
    // sahip, admin veya o hayvanla randevusu olan hekim. Diğerleri 404 alır.
    public async Task<IActionResult> Detay(int id)
    {
        var sonuc = await _asiService.TakvimAsync(id, Ben);
        if (!sonuc.Basarili)
            return NotFound();      // başkasının hayvanı da buraya düşer → 404

        // Muayene geçmişi: tamamlanan randevular ve notları, en yeni üstte (salt okunur).
        // Erişim kontrolü serviste de tekrar yapılır (yetkisizse null).
        var gecmis = await _randevuService.HayvanGecmisiAsync(id, Ben) ?? [];
        ViewBag.Muayeneler = gecmis
            .Where(r => r.Durum == WebProgramlama_odev.Models.Enums.RandevuDurumu.Tamamlandi && r.MuayeneNotu is not null)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToList();

        return View(sonuc.Veri);
    }

    // Ekle
    [Authorize(Roles = SeedData.RolUye)]
    [HttpGet]
    public IActionResult Ekle() => View("Form", new EvcilHayvanFormVM());

    [Authorize(Roles = SeedData.RolUye)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormVM vm)
    {
        if (!ModelState.IsValid)
            return View("Form", vm);

        string? fotografYolu = null;
        if (vm.Fotograf is not null)
        {
            var foto = await _fotografService.KaydetAsync(vm.Fotograf, "hayvanlar");
            if (!foto.Basarili)
            {
                ModelState.AddModelError(nameof(vm.Fotograf), foto.Mesaj!);
                return View("Form", vm);
            }
            fotografYolu = foto.Veri;
        }

        var sonuc = await _hayvanService.EkleAsync(vm.EntityyeCevir(fotografYolu), User.KullaniciId());
        if (!sonuc.Basarili)
        {
            _fotografService.Sil(fotografYolu);      // kayıt olmadıysa yüklenen fotoğraf çöp kalmasın
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
    }

    // Düzenle
    [Authorize(Roles = SeedData.RolUye)]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, Ben);
        if (hayvan is null || hayvan.SahipId != User.KullaniciId())
            return NotFound();

        return View("Form", EvcilHayvanFormVM.EntitydenOlustur(hayvan));
    }

    [Authorize(Roles = SeedData.RolUye)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormVM vm)
    {
        if (id != vm.Id)
            return BadRequest();      // adresteki id ile formdaki id farklıysa oyun oynanıyor

        var mevcut = await _hayvanService.GetirAsync(id, Ben);
        if (mevcut is null || mevcut.SahipId != User.KullaniciId())
            return NotFound();

        vm.MevcutFotografYolu = mevcut.FotografYolu;
        if (!ModelState.IsValid)
            return View("Form", vm);

        string? yeniFoto = null;
        if (vm.Fotograf is not null)
        {
            var foto = await _fotografService.KaydetAsync(vm.Fotograf, "hayvanlar");
            if (!foto.Basarili)
            {
                ModelState.AddModelError(nameof(vm.Fotograf), foto.Mesaj!);
                return View("Form", vm);
            }
            yeniFoto = foto.Veri;
        }

        var eskiFoto = mevcut.FotografYolu;
        var sonuc = await _hayvanService.GuncelleAsync(vm.EntityyeCevir(yeniFoto), Ben);
        if (!sonuc.Basarili)
        {
            _fotografService.Sil(yeniFoto);
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            return View("Form", vm);
        }

        if (yeniFoto is not null)
            _fotografService.Sil(eskiFoto);          // yeni fotoğraf geldiyse eskisini sil

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // Sil: önce onay sayfası (GET), sonra gerçek silme (POST)
    [Authorize(Roles = SeedData.RolUye)]
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, Ben);
        if (hayvan is null || hayvan.SahipId != User.KullaniciId())
            return NotFound();
        return View(hayvan);
    }

    [Authorize(Roles = SeedData.RolUye)]
    [HttpPost, ActionName("Sil")]          // aynı adres (/EvcilHayvan/Sil/5), farklı metot adı
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, Ben);
        if (hayvan is null || hayvan.SahipId != User.KullaniciId())
            return NotFound();

        var foto = hayvan.FotografYolu;
        var sonuc = await _hayvanService.SilAsync(id, Ben);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Detay), new { id });
        }

        _fotografService.Sil(foto);
        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}