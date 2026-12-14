using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Models.Entities;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Areas.Admin.Controllers;

/// <summary>Hekim yönetimi: hesap, klinik, uzmanlık, hizmet ve müsaitlik. Kurallar serviste.</summary>
[Area("Admin")]
[Authorize(Roles = SeedData.RolAdmin)]
public class VeterinerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IKlinikService _klinikService;
    private readonly IHizmetService _hizmetService;
    private readonly IUzmanlikAlaniService _uzmanlikService;

    public VeterinerController(IVeterinerService veterinerService, IKlinikService klinikService,
                               IHizmetService hizmetService, IUzmanlikAlaniService uzmanlikService)
    {
        _veterinerService = veterinerService;
        _klinikService = klinikService;
        _hizmetService = hizmetService;
        _uzmanlikService = uzmanlikService;
    }

    // GET /Admin/Veteriner?klinikId=1
    public async Task<IActionResult> Index(int? klinikId)
    {
        ViewBag.Klinikler = await _klinikService.ListeleAsync();
        ViewBag.KlinikId = klinikId;
        return View(await _veterinerService.ListeleAsync(klinikId: klinikId));
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var vm = new VeterinerFormVM();
        await SecenekleriDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormVM vm)
    {
        vm.Id = 0;
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(vm);
            return View("Form", vm);
        }

        var sonuc = await _veterinerService.OlusturAsync(vm.BilgiyeCevir());
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await SecenekleriDoldurAsync(vm);
            return View("Form", vm);
        }

        // Başlangıç müsaitliği: kliniğin çalışma saatleri (hekim hemen randevu alabilsin)
        var klinik = await _klinikService.GetirAsync(vm.KlinikId);
        await _veterinerService.MusaitlikleriKaydetAsync(sonuc.Veri!.Id,
            klinik!.CalismaSaatleri.Select(s => new VeterinerMusaitlik { Gun = s.Gun, Baslangic = s.Acilis, Bitis = s.Kapanis }).ToList());

        TempData["Basari"] = $"{sonuc.Mesaj} Müsaitliği klinik saatleriyle başlatıldı; isterseniz düzenleyin.";
        return RedirectToAction(nameof(Musaitlik), new { id = sonuc.Veri.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await _veterinerService.GetirAsync(id);
        if (hekim is null) return NotFound();

        var vm = VeterinerFormVM.EntitydenOlustur(hekim);
        await SecenekleriDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormVM vm)
    {
        vm.Id = id;                       // adresteki Id esas alınır
        vm.Sifre = null;                  // şifre bu formda değişmez
        ModelState.Remove(nameof(vm.Sifre));

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(vm);
            return View("Form", vm);
        }

        var sonuc = await _veterinerService.GuncelleAsync(id, vm.BilgiyeCevir());
        if (!sonuc.Basarili)
        {
            if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await SecenekleriDoldurAsync(vm);
            return View("Form", vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _veterinerService.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------
    // MÜSAİTLİK
    // ---------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Musaitlik(int id)
    {
        var hekim = await _veterinerService.GetirAsync(id);
        if (hekim is null) return NotFound();
        var klinik = await _klinikService.GetirAsync(hekim.KlinikId);

        var vm = new MusaitlikFormVM
        {
            VeterinerId = id,
            HekimAd = hekim.Kullanici?.AdSoyad ?? "",
            KlinikAd = klinik?.Ad ?? "",
            Gunler = KlinikFormVM.GunSirasi
                .Where(g => klinik!.CalismaSaatleri.Any(s => s.Gun == g))      // yalnızca kliniğin açık günleri
                .Select(g =>
                {
                    var k = klinik!.CalismaSaatleri.First(s => s.Gun == g);
                    var araliklar = hekim.Musaitlikler.Where(x => x.Gun == g).OrderBy(x => x.Baslangic).ToList();
                    var m = araliklar.FirstOrDefault();
                    var m2 = araliklar.Skip(1).FirstOrDefault();            // varsa ikinci aralık
                    return new MusaitlikGunuVM
                    {
                        Gun = g,
                        Calisiyor = m is not null,
                        Baslangic = (m?.Baslangic ?? k.Acilis).ToString(@"hh\:mm"),
                        Bitis = (m?.Bitis ?? k.Kapanis).ToString(@"hh\:mm"),
                        Baslangic2 = m2?.Baslangic.ToString(@"hh\:mm"),
                        Bitis2 = m2?.Bitis.ToString(@"hh\:mm"),
                        KlinikSaati = $"{k.Acilis:hh\\:mm}–{k.Kapanis:hh\\:mm}"
                    };
                }).ToList()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Musaitlik(int id, MusaitlikFormVM vm)
    {
        var hekim = await _veterinerService.GetirAsync(id);
        if (hekim is null) return NotFound();
        vm.VeterinerId = id;
        vm.HekimAd = hekim.Kullanici?.AdSoyad ?? "";
        vm.KlinikAd = hekim.Klinik?.Ad ?? "";

        var liste = new List<VeterinerMusaitlik>();
        foreach (var g in vm.Gunler.Where(g => g.Calisiyor))
        {
            if (!TimeSpan.TryParse(g.Baslangic, out var bas) || !TimeSpan.TryParse(g.Bitis, out var bit))
            {
                ModelState.AddModelError(string.Empty, $"{KlinikService.GunAdi(g.Gun)}: saatleri girin.");
                continue;
            }
            liste.Add(new VeterinerMusaitlik { Gun = g.Gun, Baslangic = bas, Bitis = bit });

            // İkinci aralık: ikisi de boşsa yok sayılır, biri boşsa hata
            var bos2 = string.IsNullOrEmpty(g.Baslangic2) && string.IsNullOrEmpty(g.Bitis2);
            if (!bos2)
            {
                if (!TimeSpan.TryParse(g.Baslangic2, out var bas2) || !TimeSpan.TryParse(g.Bitis2, out var bit2))
                    ModelState.AddModelError(string.Empty, $"{KlinikService.GunAdi(g.Gun)}: ikinci aralığın iki saatini de girin ya da ikisini de boş bırakın.");
                else
                    liste.Add(new VeterinerMusaitlik { Gun = g.Gun, Baslangic = bas2, Bitis = bit2 });
            }
        }

        if (ModelState.IsValid)
        {
            // Kurallar serviste: klinik o gün açık mı, aralık klinik saatleri içinde mi...
            var sonuc = await _veterinerService.MusaitlikleriKaydetAsync(id, liste);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
        }
        return View(vm);
    }

    private async Task SecenekleriDoldurAsync(VeterinerFormVM vm)
    {
        vm.Klinikler = await _klinikService.ListeleAsync();
        vm.Uzmanliklar = await _uzmanlikService.ListeleAsync();
        vm.Hizmetler = await _hizmetService.ListeleAsync();
    }
}
