using Microsoft.AspNetCore.Http;

namespace WebProgramlama_odev.Services.Interfaces;

public interface IFotografService
{
    // Dosyayı wwwroot/uploads/{klasor}/ altına kaydeder, web yolunu döner: "/uploads/hayvanlar/abc.jpg"
    Task<ServisSonucu<string>> KaydetAsync(IFormFile dosya, string klasor);

    // Daha önce kaydedilmiş fotoğrafı siler (yol null ise bir şey yapmaz)
    void Sil(string? webYolu);
}