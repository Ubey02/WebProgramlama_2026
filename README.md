# 🐾 Sakarya Veteriner Ağı

Birden fazla veteriner kliniğinin tek sistemden yönetildiği, ASP.NET Core MVC ile geliştirilmiş randevu ve hasta takip uygulaması.

| | |
|---|---|
| **Öğrenci** | Ubey Yarba |
| **Öğrenci No** | B231210574 |
| **Ders** | Web Programlama |
| **Ders Grubu** | 2. Öğretim A Grubu |
| **GitHub** | https://github.com/Ubey02/WebProgramlama_2026 |

---

## İçindekiler
1. [Proje hakkında](#proje-hakkında)
2. [Kullanılan teknolojiler](#kullanılan-teknolojiler)
3. [Kurulum](#kurulum)
4. [Roller ve test hesapları](#roller-ve-test-hesapları)
5. [Veritabanı (ER diyagramı)](#veritabanı-er-diyagramı)
6. [Ekran görüntüleri](#ekran-görüntüleri)
7. [REST API](#rest-api)
8. [MCP sunucusu](#mcp-sunucusu)
9. [Yapay zekâ asistanı](#yapay-zekâ-asistanı)
10. [Güvenlik](#güvenlik)
11. [Proje yapısı](#proje-yapısı)

---

## Proje hakkında

Sakarya'daki klinikler (Serdivan, Adapazarı) aynı sistemi kullanır. Her kliniğin kendi çalışma saatleri, hizmetleri ve hekimleri vardır.

**Üye (hayvan sahibi)**
- Evcil hayvanlarını fotoğrafıyla kaydeder; aşı ve muayene geçmişini görür.
- Klinik → hizmet → hekim → gün → boş saat seçerek randevu alır. Randevu "Onay Bekliyor" olarak oluşur.
- Yaklaşan randevularını iptal edebilir.
- Yapay zekâ asistanıyla sohbet ederek randevu alabilir, aşı takvimini sorabilir.
- MCP anahtarı oluşturup Claude Desktop gibi bir yapay zekâ uygulamasını hesabına bağlayabilir.

**Veteriner hekim**
- Kendi randevularını onaylar, reddeder (nedeniyle birlikte), iptal eder.
- Randevu saati içinde muayene notu (şikâyet, tanı, tedavi) girer.
- Haftalık takvimini ve hastalarının geçmişini görür; aşı kaydı ekler.

**Admin**
- Klinikleri (çalışma saatleriyle), hizmetleri, uzmanlık alanlarını ve hekimleri (müsaitlik saatleriyle) yönetir.
- Tüm randevuları ve üyeleri görür.
- **Raporlar** sayfasında hizmet bazında randevu sayısı ve ciroyu tarih/klinik filtresiyle inceler.

**Kurallar**
- Randevu yalnızca klinik açıkken, hekim müsaitken ve o saat boşken alınabilir. Çakışma kontrolü yapılır.
- Randevu alınırken hizmetin o anki süre ve ücreti kopyalanır; sonradan fiyat değişse bile eski randevu bozulmaz.
- Saati gelene kadar onaylanmayan ya da onaylandığı halde süresi içinde muayene edilmeyen randevular arka plan servisiyle **otomatik iptal edilir** ve üyeye nedeni gösterilir.

---

## Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), Areas (Admin, Hekim), View Component |
| Veri | Entity Framework Core 10 (Code First, Migration), SQL Server LocalDB, LINQ |
| Kimlik | ASP.NET Core Identity (roller: Admin, Veteriner, Uye) |
| Arayüz | Bootstrap 5, Bootstrap Icons, açık/koyu tema, jQuery Validation |
| API | REST (`[ApiController]`, DTO), `fetch` ile sayfa yenilemeden kullanım |
| Yapay zekâ | MCP sunucusu (`ModelContextProtocol.AspNetCore`), Google Gemini |
| Arka plan | `BackgroundService` ile dakikada bir otomatik iptal |

---

## Kurulum

**Gerekenler:** Visual Studio 2026 (ASP.NET ve web geliştirme iş yükü), .NET 10 SDK, SQL Server LocalDB.

1. Depoyu klonlayın ve `WebProgramlama_odev.slnx` dosyasını Visual Studio ile açın.
2. **F5** ile çalıştırın. İlk açılışta veritabanı migration'larla otomatik oluşturulur ve örnek veriler (klinikler, hizmetler, hekimler, test hesapları) eklenir.
3. *(İsteğe bağlı, yapay zekâ asistanı için)* Gemini API anahtarını **koda yazmadan** ekleyin:
   - Çözüm Gezgini'nde projeye sağ tıklayın → **Kullanıcı Parolalarını Yönet**.
   - Açılan `secrets.json` dosyasına şunu yazın:
     ```json
     { "Gemini:ApiKey": "BURAYA_KENDİ_ANAHTARINIZ" }
     ```
   - Anahtar bilgisayarınızda, proje klasörünün dışında saklanır; GitHub'a gitmez. Anahtar yoksa asistan "yapılandırılmamış" mesajı verir, sitenin geri kalanı çalışır.

---

## Roller ve test hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b231210574@sakarya.edu.tr | sau |
| Veteriner (Serdivan) | ayse.yilmaz@vetklinik.com | vet123 |
| Veteriner (Serdivan) | mehmet.kaya@vetklinik.com | vet123 |
| Veteriner (Adapazarı) | elif.sahin@vetklinik.com | vet123 |
| Üye | zeynep@test.com | uye123 |
| Üye | can@test.com | uye123 |

> Üst üste 5 hatalı girişte hesap 5 dakika kilitlenir.

---

## Veritabanı (ER diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers ||--o| Veteriner : "hekim hesabı"
    Klinik ||--o{ KlinikCalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    Veteriner ||--o{ VeterinerUzmanlik : ""
    UzmanlikAlani ||--o{ VeterinerUzmanlik : ""
    Veteriner ||--o{ VeterinerHizmet : ""
    Hizmet ||--o{ VeterinerHizmet : ""
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "alır"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "türü"
    Randevu ||--o| MuayeneNotu : "sonucu"

    AspNetUsers {
        string Id PK
        string AdSoyad
        string Email
        string PhoneNumber
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    KlinikCalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeSpan Acilis
        TimeSpan Kapanis
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string KullaniciId FK
        int KlinikId FK
        string Unvan
        string Biyografi
    }
    VeterinerUzmanlik {
        int VeterinerId PK,FK
        int UzmanlikAlaniId PK,FK
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan Baslangic
        TimeSpan Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        HayvanTuru Tur
        string Irk
        DateTime DogumTarihi
        double Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
        string Notlar
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string SahipNotu
        string RedNedeni
        DateTime OlusturmaTarihi
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Sikayet
        string Tani
        string Tedavi
        string Not
        DateTime OlusturmaTarihi
    }
```

**Randevu durumları:** Onay Bekliyor → Onaylandı → Tamamlandı, ya da Reddedildi / İptal Edildi.

---

## Ekran görüntüleri

> Görüntüler `docs/ekran/` klasöründedir.

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran/01-ana-sayfa.png) | **Randevu alma** ![Randevu alma](docs/ekran/02-randevu-al.png) |
| **Randevularım** ![Randevularım](docs/ekran/03-randevularim.png) | **Hayvan kartı (aşı ve muayene geçmişi)** ![Hayvan kartı](docs/ekran/04-hayvan-karti.png) |
| **Hekim paneli** ![Hekim paneli](docs/ekran/05-hekim-paneli.png) | **Muayene formu** ![Muayene](docs/ekran/06-muayene.png) |
| **Admin paneli** ![Admin paneli](docs/ekran/07-admin-paneli.png) | **Raporlar** ![Raporlar](docs/ekran/08-raporlar.png) |
| **Yapay zekâ asistanı** ![Asistan](docs/ekran/09-asistan.png) | **Hata sayfası (404)** ![404](docs/ekran/10-hata-404.png) |

---

## REST API

Tüm cevaplar JSON'dur. Hata cevapları `{ "hata": "açıklama" }` biçimindedir. Korumalı uç noktalar tarayıcıdaki oturum çerezini kullanır.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/hizmetler?klinikId=` | Herkes | Hizmet listesi (isteğe bağlı klinik filtresi) |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet |
| GET | `/api/hekimler?klinikId=&uzmanlikId=` | Herkes | Hekim listesi (filtreli) |
| GET | `/api/hekimler/{id}` | Herkes | Tek hekim (uzmanlık, hizmet, çalışma günleri) |
| GET | `/api/randevular/{id}` | Üye | Kendi randevusu (başkasınınki 404) |
| POST | `/api/randevular` | Üye | Randevu oluşturur |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=&klinikId=` | Admin | Hizmet bazında randevu ve ciro raporu |
| POST | `/api/asistan` | Üye | Yapay zekâ asistanına mesaj gönderir |

**Durum kodları:** `200` başarılı · `201` oluşturuldu · `400` geçersiz veri · `401` giriş yapılmamış · `403` yetkisiz rol · `404` bulunamadı · `409` saat dolu

### Örnek: hizmet getir
```http
GET /api/hizmetler/7
```
```json
200 OK
{
  "id": 7,
  "ad": "Genel Muayene",
  "klinik": "Pati Veteriner – Adapazarı",
  "aciklama": "Genel sağlık kontrolü",
  "sureDakika": 30,
  "ucret": 700
}
```
```http
GET /api/hizmetler/999
```
```json
404 Not Found
{ "hata": "999 numaralı hizmet bulunamadı." }
```

### Örnek: hekim getir
```http
GET /api/hekimler/3
```
```json
200 OK
{
  "id": 3,
  "adSoyad": "Elif Şahin",
  "unvan": "Vet. Hekim",
  "klinik": "Pati Veteriner – Adapazarı",
  "biyografi": "Kedi-köpek iç hastalıkları ve koruyucu hekimlik.",
  "uzmanliklar": ["Küçük Hayvan", "İç Hastalıkları"],
  "hizmetler": ["Genel Muayene", "Aşı Uygulaması", "Tıraş ve Bakım", "Kontrol Muayenesi"],
  "calismaGunleri": ["Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"]
}
```

### Örnek: randevu oluştur (üye)
```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 3,
  "hizmetId": 7,
  "baslangicZamani": "2026-12-21T10:00:00",
  "sahipNotu": "İştahsızlık var"
}
```
```json
201 Created
Location: /api/randevular/31

{
  "id": 31,
  "hayvan": "Pamuk",
  "hekim": "Elif Şahin",
  "hizmet": "Genel Muayene",
  "klinik": "Pati Veteriner – Adapazarı",
  "baslangicZamani": "2026-12-21T10:00:00",
  "bitisZamani": "2026-12-21T10:30:00",
  "ucret": 700,
  "durum": "Onay Bekliyor"
}
```
Hatalı istek örnekleri:
```json
400 Bad Request   { "hata": "Geçmiş bir saate randevu alınamaz." }
409 Conflict      { "hata": "Elif Şahin 10:00-10:30 arası dolu. ..." }
404 Not Found     { "hata": "Evcil hayvan bulunamadı." }
```

### Örnek: hizmet raporu (admin)
```http
GET /api/raporlar/hizmetler?klinikId=2&baslangic=2026-12-01&bitis=2026-12-31
```
```json
200 OK
[
  {
    "hizmetId": 7,
    "hizmet": "Genel Muayene",
    "klinik": "Pati Veteriner – Adapazarı",
    "randevuSayisi": 4,
    "tamamlananSayisi": 2,
    "ciro": 1400
  }
]
```
Başlangıç bitişten sonraysa: `400 { "hata": "Başlangıç tarihi bitiş tarihinden sonra olamaz." }`

**API'nin sitede kullanıldığı yerler:** Randevu alma sayfası (hizmet, hekim ve boş saat seçimi) ve Admin → Raporlar sayfası, sayfa yenilenmeden `fetch` ile veri çeker.

---

## MCP sunucusu

**MCP (Model Context Protocol):** Yapay zekâ uygulamalarının (Claude Desktop, MCP Inspector vb.) bir sistemin "araçlarını" güvenli şekilde çağırabilmesi için ortak bir dil. Bu proje bir MCP sunucusu içerir; üye kendi hesabını bir yapay zekâ uygulamasına bağlayıp onunla randevu alabilir.

- **Adres:** `https://localhost:7014/mcp` (Streamable HTTP)
- **Kimlik doğrulama:** `Authorization: Bearer <MCP anahtarı>`. Üye anahtarını sağ üstteki kullanıcı menüsünden **Yapay zekâ anahtarım** sayfasında oluşturur. Anahtar yalnızca bir kez gösterilir, veritabanında özeti (hash) saklanır, istenince iptal edilebilir.
- Anahtarsız ya da geçersiz anahtarla istek `401` alır. Her araç yalnızca anahtar sahibinin kendi verisiyle çalışır.

| Araç | Tür | Parametreler | Ne yapar? |
|---|---|---|---|
| `hayvanlarim` | Okuma | — | Üyenin evcil hayvanlarını listeler |
| `asi_takvimi` | Okuma | `hayvanAdi` | Geçmiş, yaklaşan ve geciken aşılar |
| `hizmetler` | Okuma | — | Hizmetler (id, klinik, süre, ücret) |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekimler ve saatler |
| `randevu_olustur` | Yazma | `hayvanAdi`, `veterinerId`, `hizmetId`, `baslangic`, `not` | "Onay Bekliyor" randevu oluşturur |

### MCP Inspector ile deneme
```powershell
npx @modelcontextprotocol/inspector
```
Transport: **Streamable HTTP**, URL: `https://localhost:7014/mcp`, Authentication → Bearer Token: üyenin MCP anahtarı → **Connect** → **Tools** → **List Tools**.

![MCP Inspector](docs/ekran/11-mcp-inspector.png)

---

## Yapay zekâ asistanı

Üye girişi yapıldığında sağ alttaki düğmeyle açılan sohbet penceresi. Google Gemini, MCP sunucusundaki **aynı araçları** kullanır. Örneğin "Pamuk için yarın genel muayene almak istiyorum" denildiğinde boş saatleri bulur ve onay alarak randevuyu oluşturur. Asistan sadece üyenin kendi verisine erişebilir.

---

## Güvenlik

- **Yetkilendirme:** Her controller rolüne göre korunur (`[Authorize(Roles = ...)]`). Başkasının kaydına adres çubuğundan erişim 404 döner (IDOR koruması, servis katmanında sahiplik kontrolü).
- **CSRF:** Tüm form POST'larında `[ValidateAntiForgeryToken]`.
- **XSS:** Razor otomatik kodlama; JavaScript tarafında `textContent`, `Html.Raw` kullanılmaz.
- **Doğrulama:** İstemci (jQuery Validation) ve sunucu (DataAnnotations + servis kuralları) tarafında.
- **Giriş:** Açık yönlendirme koruması (`Url.IsLocalUrl`); 5 hatalı denemede 5 dakika hesap kilidi.
- **Dosya yükleme:** 2 MB sınırı, uzantı + dosya imzası (gerçekten JPG/PNG/WEBP mi) kontrolü, rastgele dosya adı.
- **Gizli bilgiler:** API anahtarı User Secrets'ta; depoda parola/anahtar yok.
- **Başlıklar:** `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, HSTS.
- **Hata sayfaları:** 404 ve 500 için Türkçe sayfa; teknik ayrıntı kullanıcıya gösterilmez.

---

## Proje yapısı

```
WebProgramlama_odev/
├── Areas/
│   ├── Admin/          # klinik, hizmet, hekim, uzmanlık, üye, randevu, rapor yönetimi
│   └── Hekim/          # hekim paneli: randevular, muayene, takvim, hastalar
├── Controllers/        # üye ve genel sayfalar
│   └── Api/            # REST API controller'ları
├── Helpers/            # yardımcı sınıflar
├── Data/               # DbContext, örnek veri (SeedData)
├── Migrations/         # EF Core migration dosyaları
├── Mcp/                # MCP araçları ve anahtar doğrulama
├── Models/
│   ├── Entities/       # veritabanı tabloları
│   ├── Enums/          # randevu durumu, hayvan türü
│   └── Dtos/           # API giriş/çıkış modelleri
├── Services/           # iş kuralları (MVC, API ve MCP aynı servisleri kullanır)
├── ViewModels/         # form modelleri ve doğrulama kuralları
├── ViewComponents/     # menüler
├── Views/              # Razor sayfaları
└── wwwroot/            # CSS, JS, kütüphaneler, yüklenen fotoğraflar
```

