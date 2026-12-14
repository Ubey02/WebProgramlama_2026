using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using WebProgramlama_odev.Mcp;

namespace WebProgramlama_odev.Services;

/// <summary>Sohbetteki bir mesaj. Rol: "kullanici" ya da "asistan".</summary>
public record SohbetMesaji(string Rol, string Metin);

/// <summary>
/// Site içi yapay zekâ asistanı (Google Gemini).
///
/// Gemini veritabanımızı GÖREMEZ. Ona bir araç listesi veriyoruz; ihtiyaç duyarsa
/// "şu aracı çalıştır" diyor, biz de MCP'de yazdığımız AYNI aracı (VeterinerAraclari)
/// giriş yapan üye adına çalıştırıp sonucu geri veriyoruz.
/// → İş kuralları yine tek yerde: servis katmanı.
/// </summary>
public class AsistanService
{
    private const int EnFazlaTur = 6;           // araç döngüsü en fazla 6 kez döner
    private const int EnFazlaMesaj = 12;        // Gemini'ye son 12 mesaj gider (maliyet/hız)

    private readonly HttpClient _http;
    private readonly IConfiguration _ayarlar;
    private readonly VeterinerAraclari _araclar;
    private readonly ILogger<AsistanService> _log;

    public AsistanService(HttpClient http, IConfiguration ayarlar, VeterinerAraclari araclar, ILogger<AsistanService> log)
    {
        _http = http;
        _ayarlar = ayarlar;
        _araclar = araclar;
        _log = log;
    }

    // Anahtar girilmiş mi? (Hocanın bilgisayarında yoksa sohbet "yapılandırılmadı" der, site bozulmaz)
    public bool Hazir => !string.IsNullOrWhiteSpace(_ayarlar["Gemini:ApiKey"]);

    /// <summary>Sohbet geçmişini alır, asistanın cevabını döner. Hata olursa null.</summary>
    public async Task<string?> SorAsync(List<SohbetMesaji> gecmis, ClaimsPrincipal kullanici, CancellationToken iptal)
    {
        // 1) Sohbet geçmişini Gemini'nin biçimine çevir: "asistan" → "model", diğerleri → "user"
        var icerik = new JsonArray();
        foreach (var m in gecmis.TakeLast(EnFazlaMesaj))
            icerik.Add(Mesaj(m.Rol == "asistan" ? "model" : "user", new JsonObject { ["text"] = m.Metin }));

        // 2) Araç döngüsü
        for (var tur = 0; tur < EnFazlaTur; tur++)
        {
            var cevap = await GeminiyeSorAsync(icerik, iptal);
            if (cevap is null) return null;

            var parcalar = cevap["parts"]?.AsArray() ?? [];
            var aracIstekleri = parcalar.Where(p => p?["functionCall"] is not null).ToList();

            // Araç istemediyse: bu bir CEVAP → metin parçalarını birleştir ve bitir
            if (aracIstekleri.Count == 0)
                return string.Concat(parcalar.Select(p => p?["text"]?.GetValue<string>())).Trim();

            // Araç istedi: önce Gemini'nin kendi mesajını geçmişe AYNEN ekle
            // (içindeki gizli "thoughtSignature" bilgisi korunmalı, yoksa Gemini hata verir)
            icerik.Add(cevap.DeepClone());

            // İstenen her aracı çalıştır, sonuçları tek mesajda geri ver
            var sonuclar = new JsonArray();
            foreach (var istek in aracIstekleri)
            {
                var ad = istek!["functionCall"]!["name"]!.GetValue<string>();
                var argumanlar = istek["functionCall"]!["args"] as JsonObject ?? [];
                var sonuc = await AraciCalistirAsync(ad, argumanlar, kullanici);

                sonuclar.Add(new JsonObject
                {
                    ["functionResponse"] = new JsonObject { ["name"] = ad, ["response"] = sonuc }
                });
            }
            icerik.Add(new JsonObject { ["role"] = "user", ["parts"] = sonuclar });
        }

        return "Bu soruyu yanıtlamak çok fazla adım gerektirdi, lütfen daha kısa sorar mısınız?";
    }

    // -----------------------------------------------------------------
    // Gemini'yi çağır (REST): bir "content" (rol + parçalar) döner.
    // Geçici hatalarda (429, 500, 503, 504, ağ kopması) 2 sn bekleyip BİR KEZ daha dener.
    // -----------------------------------------------------------------
    private const int EnFazlaDeneme = 2;

    private async Task<JsonObject?> GeminiyeSorAsync(JsonArray icerik, CancellationToken iptal)
    {
        var model = _ayarlar["Gemini:Model"] ?? "gemini-3.5-flash-lite";
        var adres = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent";

        var govde = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = Talimat() }) },
            ["contents"] = icerik.DeepClone(),
            ["tools"] = new JsonArray(new JsonObject { ["functionDeclarations"] = AracTanimlari() })
        }.ToJsonString();

        for (var deneme = 1; deneme <= EnFazlaDeneme; deneme++)
        {
            // Her denemede YENİ istek nesnesi: bir kez gönderilen HttpRequestMessage tekrar gönderilemez
            using var istek = new HttpRequestMessage(HttpMethod.Post, adres)
            {
                Content = new StringContent(govde, System.Text.Encoding.UTF8, "application/json")
            };
            istek.Headers.Add("x-goog-api-key", _ayarlar["Gemini:ApiKey"]);   // anahtar ADRESTE değil BAŞLIKTA

            try
            {
                using var yanit = await _http.SendAsync(istek, iptal);
                var metin = await yanit.Content.ReadAsStringAsync(iptal);

                if (yanit.IsSuccessStatusCode)
                    return JsonNode.Parse(metin)?["candidates"]?[0]?["content"] as JsonObject;

                var kod = (int)yanit.StatusCode;
                var gecici = kod is 429 or 500 or 503 or 504;

                if (gecici && deneme < EnFazlaDeneme)
                {
                    _log.LogInformation("Gemini geçici hata {Kod}, {Deneme}. deneme; 2 sn sonra tekrar.", kod, deneme);
                    await Task.Delay(TimeSpan.FromSeconds(2), iptal);
                    continue;                                   // döngünün başına: tekrar dene
                }

                _log.LogWarning("Gemini hatası {Kod}: {Metin}", kod, metin);
                return null;                                    // kalıcı hata ya da son deneme
            }
            catch (HttpRequestException ex) when (deneme < EnFazlaDeneme)
            {
                // Ağ anlık koptu: bekle ve tekrar dene
                _log.LogInformation(ex, "Gemini'ye ulaşılamadı, {Deneme}. deneme; 2 sn sonra tekrar.", deneme);
                await Task.Delay(TimeSpan.FromSeconds(2), iptal);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                // Son denemede ağ hatası, zaman aşımı ya da bozuk cevap: vazgeç
                _log.LogWarning(ex, "Gemini'ye ulaşılamadı");
                return null;
            }
        }
        return null;
    }

    // -----------------------------------------------------------------
    // Gemini'nin istediği aracı çalıştır (MCP araçlarının AYNISI)
    // -----------------------------------------------------------------
    private async Task<JsonObject> AraciCalistirAsync(string ad, JsonObject a, ClaimsPrincipal kullanici)
    {
        try
        {
            // "kullanici" parametresini GEMİNİ VERMİYOR; giriş yapan üyeden geliyor → başkası adına işlem yok
            object sonuc = ad switch
            {
                "hayvanlarim" => await _araclar.Hayvanlarim(kullanici),
                "asi_takvimi" => await _araclar.AsiTakvimi(kullanici, Metin(a, "hayvanAdi")),
                "hizmetler" => await _araclar.Hizmetler(),
                "uygun_saatler" => await _araclar.UygunSaatler(Sayi(a, "hizmetId"), Metin(a, "tarih")),
                "randevu_olustur" => await _araclar.RandevuOlustur(kullanici, Metin(a, "hayvanAdi"),
                                        Sayi(a, "veterinerId"), Sayi(a, "hizmetId"), Metin(a, "baslangic"),
                                        a["not"]?.ToString()),
                _ => throw new McpException($"'{ad}' adında bir araç yok.")
            };
            return new JsonObject { ["sonuc"] = JsonSerializer.SerializeToNode(sonuc) };
        }
        catch (McpException ex)
        {
            // Servisin Türkçe hata mesajı (ör. "10:00-10:30 arası dolu") Gemini'ye iletilir, o da açıklar
            return new JsonObject { ["hata"] = ex.Message };
        }
    }

    private static string Metin(JsonObject a, string ad) =>
        a[ad]?.ToString() ?? throw new McpException($"'{ad}' bilgisi eksik.");

    private static int Sayi(JsonObject a, string ad) =>
        a[ad] is JsonValue v && v.TryGetValue<double>(out var d) ? (int)d
        : int.TryParse(a[ad]?.ToString(), out var i) ? i
        : throw new McpException($"'{ad}' bir sayı olmalı.");

    private static JsonObject Mesaj(string rol, JsonObject parca) =>
        new() { ["role"] = rol, ["parts"] = new JsonArray(parca) };

    // -----------------------------------------------------------------
    // Gemini'ye verilen talimat (asistanın "kişiliği" ve kuralları)
    // -----------------------------------------------------------------
    private static string Talimat() => $"""
        Sen Sakarya Veteriner Ağı'nın yardımcı asistanısın. Her zaman Türkçe, kısa ve samimi cevap ver.
        Bugünün tarihi: {DateTime.Today:yyyy-MM-dd dddd}.

        - Kullanıcının hayvanları, aşıları, hizmetler, boş saatler ve randevular hakkındaki sorularda
          MUTLAKA araçları kullan; bu bilgileri asla tahmin etme veya uydurma.
        - Hizmet ve hekim numaralarını kullanıcıya sorma; hizmetler ve uygun_saatler araçlarından bul.
        - randevu_olustur aracını çağırmadan önce hayvan, hizmet, hekim, tarih ve saati özetleyip
          kullanıcıdan açıkça "evet" onayı al.
        - Araç "hata" dönerse nedenini kullanıcıya anlaşılır şekilde açıkla.
        - Evcil hayvan bakımı, beslenme, davranış gibi genel sorulara kendi bilginle cevap verebilirsin.
          Sağlık sorularında bunun tavsiye niteliğinde olmadığını ve hekime danışılması gerektiğini belirt.
        - Cevaplarını düz metin olarak yaz; tablo veya kod kullanma.
        """;

    // -----------------------------------------------------------------
    // Araç tanımları: Gemini araçları SADECE bu açıklamalardan tanır
    // -----------------------------------------------------------------
    private static JsonArray AracTanimlari() =>
    [
        Arac("hayvanlarim", "Kullanıcının evcil hayvanlarını listeler.", []),
        Arac("asi_takvimi", "Bir evcil hayvanın geçmiş, yaklaşan ve geciken aşılarını döner.",
            new() { ["hayvanAdi"] = Ozellik("string", "Hayvanın adı, ör. Pamuk") }),
        Arac("hizmetler", "Kliniklerin hizmetlerini listeler (id, ad, klinik, süre, ücret).", []),
        Arac("uygun_saatler", "Bir gün için seçilen hizmette boş olan hekimleri ve saatleri listeler.",
            new()
            {
                ["hizmetId"] = Ozellik("integer", "Hizmet numarası (hizmetler aracından)"),
                ["tarih"] = Ozellik("string", "yyyy-MM-dd biçiminde tarih")
            }),
        Arac("randevu_olustur", "Onay Bekliyor durumunda randevu oluşturur. Önce kullanıcı onayı alınmalı.",
            new()
            {
                ["hayvanAdi"] = Ozellik("string", "Hayvanın adı"),
                ["veterinerId"] = Ozellik("integer", "Hekim numarası (uygun_saatler aracından)"),
                ["hizmetId"] = Ozellik("integer", "Hizmet numarası"),
                ["baslangic"] = Ozellik("string", "yyyy-MM-ddTHH:mm biçiminde başlangıç"),
                ["not"] = Ozellik("string", "İsteğe bağlı not")
            },
            zorunlu: ["hayvanAdi", "veterinerId", "hizmetId", "baslangic"])
    ];

    private static JsonObject Arac(string ad, string aciklama, JsonObject ozellikler, string[]? zorunlu = null)
    {
        var parametreler = new JsonObject { ["type"] = "object", ["properties"] = ozellikler };
        // Zorunlu alan listesi verilmediyse, tüm özellikler zorunlu sayılır
        var liste = zorunlu ?? ozellikler.Select(o => o.Key).ToArray();
        if (liste.Length > 0)
            parametreler["required"] = new JsonArray(liste.Select(z => (JsonNode)z).ToArray());

        return new JsonObject { ["name"] = ad, ["description"] = aciklama, ["parameters"] = parametreler };
    }

    private static JsonObject Ozellik(string tur, string aciklama) =>
        new() { ["type"] = tur, ["description"] = aciklama };
}