using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Services.Interfaces;

public interface IEvcilHayvanService
{
    // Üyenin KENDİ hayvanları (sahipId ile süzülür)
    Task<List<EvcilHayvan>> HayvanlarimAsync(string sahipId);

    // Erişim yoksa da null döner (404): başkasının hayvanının varlığı bile belli olmasın
    Task<EvcilHayvan?> GetirAsync(int id, IslemYapan kim);


    Task<ServisSonucu<EvcilHayvan>> EkleAsync(EvcilHayvan hayvan, string sahipId);
    Task<ServisSonucu> GuncelleAsync(EvcilHayvan hayvan, IslemYapan kim);
    Task<ServisSonucu> SilAsync(int id, IslemYapan kim);

    // Diğer servisler (Aşı, Randevu) de kullanacak: bu kişi bu hayvanı görebilir mi?
    Task<bool> ErisimVarMiAsync(int hayvanId, IslemYapan kim);

    // Hekimin hastaları: kendisinde en az bir randevusu olan hayvanlar (ad veya sahip adına göre arama)
    Task<List<EvcilHayvan>> HekiminHastalariAsync(string hekimKullaniciId, string? ara = null);
}