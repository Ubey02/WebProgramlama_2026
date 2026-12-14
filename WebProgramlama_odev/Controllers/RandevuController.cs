using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebProgramlama_odev.Data;
using WebProgramlama_odev.Helpers;
using WebProgramlama_odev.Services;
using WebProgramlama_odev.Services.Interfaces;
using WebProgramlama_odev.ViewModels;

namespace WebProgramlama_odev.Controllers;

/// <summary>Üyenin randevuları: listeleme, yeni randevu, iptal.</summary>
[Authorize(Roles = SeedData.RolUye)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly IKlinikService _klinikService;

    public RandevuController(IRandevuService randevuService, IEvcilHayvanService hayvanService,
                             IHizmetService hizmetService, IKlinikService klinikService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
        _klinikService = klinikService;
    }

    private IslemYapan Ben => IslemYapan.Kimden(User);

    // GET /Randevu → Randevularım
    public async Task<IActionResult> Index()
    {
        var randevular = await _randevuService.RandevularimAsync(User.KullaniciId());
        return View(randevular);
    }

    // GET /Randevu/Olustur?hizmetId=3&hayvanId=1  (ikisi de isteğe bağlı, formu önceden doldurur)
    [HttpGet]
    public async Task<IActionResult> Olustur(int? hizmetId, int? hayvanId)
    {
        var vm = new RandevuFormVM
        {
            HizmetId = hizmetId,
            EvcilHayvanId = hayvanId,
            Tarih = DateTime.Today.AddDays(1)
        };
        await ListeleriDoldurAsync(vm);
        // Hizmet adresten geldiyse kliniğini seç; tek klinik varsa onu seç
        if (hizmetId.HasValue)
            vm.KlinikId = vm.HizmetListesi.FirstOrDefault(h => h.Id == hizmetId)?.KlinikId;
        else if (vm.Klinikler.Count == 1)
            vm.KlinikId = int.Parse(vm.Klinikler[0].Value);

        if (vm.Hayvanlar.Count == 0)
        {
            TempData["Hata"] = "Randevu almak için önce bir hayvan eklemelisiniz.";
            return RedirectToAction("Ekle", "EvcilHayvan");
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuFormVM vm)
    {
        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(vm);
            return View(vm);
        }

        var istek = new RandevuIstegi
        {
            EvcilHayvanId = vm.EvcilHayvanId!.Value,
            HizmetId = vm.HizmetId!.Value,
            VeterinerId = vm.VeterinerId!.Value,
            BaslangicZamani = vm.BaslangicZamani(),
            SahipNotu = vm.SahipNotu
        };

        // Tüm kurallar serviste: hayvan senin mi, hekim bu hizmeti veriyor mu, çakışma var mı...
        var sonuc = await _randevuService.OlusturAsync(istek, Ben);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj!);
            await ListeleriDoldurAsync(vm);
            return View(vm);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // GET /Randevu/UygunSaatler?hizmetId=1&tarih=2026-12-14  → JSON (sayfadaki JavaScript çağırır)
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
    {
        var sonuc = await _randevuService.UygunSaatlerAsync(hizmetId, tarih);
        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj });      // 400 + açıklama

        return Json(new
        {
            mesaj = sonuc.Mesaj,
            hekimler = sonuc.Veri!.Select(h => new
            {
                veterinerId = h.Veteriner.Id,
                ad = $"{h.Veteriner.Unvan} {h.Veteriner.Kullanici?.AdSoyad}",
                // Boş ve dolu saatleri tek listede, saat sırasıyla gönder
                saatler = h.Saatler.Select(s => new { saat = s.ToString("HH:mm"), dolu = false })
                    .Concat(h.DoluSaatler.Select(s => new { saat = s.ToString("HH:mm"), dolu = true }))
                    .OrderBy(x => x.saat)
            })
        });
    }

    // POST /Randevu/Iptal/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, Ben);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // Açılır listeler: YALNIZCA kendi hayvanları (IDOR koruması)
    private async Task ListeleriDoldurAsync(RandevuFormVM vm)
    {
        var hayvanlar = await _hayvanService.HayvanlarimAsync(User.KullaniciId());
        vm.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem($"{h.Ad} ({h.Tur.GorunenAd()})", h.Id.ToString()))
            .ToList();

        var klinikler = await _klinikService.ListeleAsync();
        vm.Klinikler = klinikler
            .Select(k => new SelectListItem(k.Ad, k.Id.ToString()))
            .ToList();

        vm.HizmetListesi = await _hizmetService.ListeleAsync();
    }
}