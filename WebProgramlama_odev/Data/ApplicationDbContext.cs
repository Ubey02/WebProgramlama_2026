using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebProgramlama_odev.Models.Entities;

namespace WebProgramlama_odev.Data;

/// <summary>
/// Uygulamanın veritabanına açılan tek kapı (hocanın KampusKitapContext'i gibi).
///
/// IdentityDbContext<ApplicationUser>'dan türüyor: üyelik tabloları (AspNetUsers,
/// AspNetRoles ...) hazır geliyor, kullanıcı sınıfı olarak da bizim ApplicationUser'ımız kullanılıyor.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // Her DbSet = bir tablo. Tablonun adını özelliğin adı verir.
    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<UzmanlikAlani> UzmanlikAlanlari { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<VeterinerUzmanlik> VeterinerUzmanliklari { get; set; }
    public DbSet<VeterinerHizmet> VeterinerHizmetleri { get; set; }
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<MuayeneNotu> MuayeneNotlari { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ÖNCE Identity'nin kendi ayarları. Bu satır silinirse Identity tabloları bozulur.
        base.OnModelCreating(modelBuilder);

        // ---------------------------------------------------------------
        // 1) Metin uzunlukları
        // Entity'lere attribute yazmadık (hocanın stili). Uzunluk verilmezse
        // SQL Server her metni nvarchar(MAX) yapar, o yüzden burada sınırlıyoruz.
        // ---------------------------------------------------------------
        modelBuilder.Entity<ApplicationUser>().Property(x => x.AdSoyad).HasMaxLength(100);

        modelBuilder.Entity<Klinik>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100);
            e.Property(x => x.Adres).HasMaxLength(250);
            e.Property(x => x.Telefon).HasMaxLength(20);
        });

        modelBuilder.Entity<Hizmet>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100);
            e.Property(x => x.Aciklama).HasMaxLength(500);
            e.Property(x => x.Ucret).HasPrecision(18, 2);   // 18 basamak, 2'si kuruş
        });

        modelBuilder.Entity<UzmanlikAlani>().Property(x => x.Ad).HasMaxLength(100);

        modelBuilder.Entity<Veteriner>(e =>
        {
            e.Property(x => x.Unvan).HasMaxLength(50);
            e.Property(x => x.Biyografi).HasMaxLength(1000);
        });

        modelBuilder.Entity<EvcilHayvan>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(50);
            e.Property(x => x.Irk).HasMaxLength(50);
            e.Property(x => x.FotografYolu).HasMaxLength(255);
        });

        modelBuilder.Entity<AsiKaydi>(e =>
        {
            e.Property(x => x.AsiAdi).HasMaxLength(100);
            e.Property(x => x.Notlar).HasMaxLength(500);
        });

        modelBuilder.Entity<Randevu>(e =>
        {
            e.Property(x => x.Ucret).HasPrecision(18, 2);
            e.Property(x => x.SahipNotu).HasMaxLength(500);
            e.Property(x => x.RedNedeni).HasMaxLength(500);
        });

        modelBuilder.Entity<MuayeneNotu>(e =>
        {
            e.Property(x => x.Sikayet).HasMaxLength(500);
            e.Property(x => x.Tani).HasMaxLength(500);
            e.Property(x => x.Tedavi).HasMaxLength(1000);
            e.Property(x => x.Not).HasMaxLength(2000);
        });

        // ---------------------------------------------------------------
        // 2) Çoka-çok ara tablolar: birleşik anahtar (composite key)
        // Ara tabloda Id yok. Anahtar iki sütunun BİRLİKTE benzersiz olması:
        // aynı hekime aynı uzmanlık iki kez eklenemez.
        // ---------------------------------------------------------------
        modelBuilder.Entity<VeterinerUzmanlik>()
            .HasKey(x => new { x.VeterinerId, x.UzmanlikAlaniId });

        modelBuilder.Entity<VeterinerHizmet>()
            .HasKey(x => new { x.VeterinerId, x.HizmetId });

        // ---------------------------------------------------------------
        // 3) Silme davranışları (DeleteBehavior)
        // Cascade  = "ana kayıt silinince bağlı kayıtlar da silinsin"
        // Restrict = "bağlı kayıt varken ana kayıt SİLİNEMESİN"
        // SQL Server, bir tabloya birden çok yoldan Cascade gelmesine izin vermez
        // ("multiple cascade paths" hatası). Bu yüzden riskli yerler Restrict.
        // ---------------------------------------------------------------

        // Hekimi veya hizmeti olan bir klinik silinemesin.
        modelBuilder.Entity<Veteriner>()
            .HasOne(x => x.Klinik).WithMany(k => k.Veterinerler)
            .HasForeignKey(x => x.KlinikId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Hizmet>()
            .HasOne(x => x.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(x => x.KlinikId).OnDelete(DeleteBehavior.Restrict);

        // Hekim kaydı varken kullanıcı hesabı silinemesin.
        modelBuilder.Entity<Veteriner>()
            .HasOne(x => x.Kullanici).WithMany()
            .HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Restrict);

        // Bir kullanıcının aynı anda yalnızca bir hekim kaydı olabilir.
        modelBuilder.Entity<Veteriner>().HasIndex(x => x.KullaniciId).IsUnique();

        // Randevu geçmiştir, kaybolmamalı: hayvan, hekim veya hizmet
        // silinmek istense bile randevusu varsa silinemesin.
        modelBuilder.Entity<Randevu>(e =>
        {
            e.HasOne(x => x.EvcilHayvan).WithMany(h => h.Randevular)
             .HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Veteriner).WithMany(v => v.Randevular)
             .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Hizmet).WithMany()
             .HasForeignKey(x => x.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // Çakışma sorgusu "bu hekimin bu tarihteki randevuları" diye arayacak,
            // bu index (dizin) o aramayı hızlandırır.
            e.HasIndex(x => new { x.VeterinerId, x.BaslangicZamani });
        });

        // Bire-bir: bir randevunun en fazla bir muayene notu olur.
        // Randevu silinirse notu da silinsin (Cascade).
        modelBuilder.Entity<MuayeneNotu>()
            .HasOne(x => x.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(x => x.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // ---------------------------------------------------------------
        // 4) SEED (HasData): sabit başlangıç verileri
        // Bu satırlar migration'a InsertData olarak yazılır. Id'leri biz veririz.
        // ---------------------------------------------------------------
        modelBuilder.Entity<Klinik>().HasData(
        new Klinik { Id = 1, Ad = "Pati Veteriner – Serdivan", Adres = "Serdivan / Sakarya", Telefon = "0264 555 00 00" },
        new Klinik { Id = 2, Ad = "Pati Veteriner – Adapazarı", Adres = "Adapazarı / Sakarya", Telefon = "0264 555 11 11" });

        // Pazartesi-Cuma 09:00-18:00, Cumartesi 10:00-16:00, Pazar kapalı (satır yok)
        modelBuilder.Entity<KlinikCalismaSaati>().HasData(
            new KlinikCalismaSaati { Id = 1, KlinikId = 1, Gun = DayOfWeek.Monday, Acilis = new TimeSpan(9, 0, 0), Kapanis = new TimeSpan(18, 0, 0) },
            new KlinikCalismaSaati { Id = 2, KlinikId = 1, Gun = DayOfWeek.Tuesday, Acilis = new TimeSpan(9, 0, 0), Kapanis = new TimeSpan(18, 0, 0) },
            new KlinikCalismaSaati { Id = 3, KlinikId = 1, Gun = DayOfWeek.Wednesday, Acilis = new TimeSpan(9, 0, 0), Kapanis = new TimeSpan(18, 0, 0) },
            new KlinikCalismaSaati { Id = 4, KlinikId = 1, Gun = DayOfWeek.Thursday, Acilis = new TimeSpan(9, 0, 0), Kapanis = new TimeSpan(18, 0, 0) },
            new KlinikCalismaSaati { Id = 5, KlinikId = 1, Gun = DayOfWeek.Friday, Acilis = new TimeSpan(9, 0, 0), Kapanis = new TimeSpan(18, 0, 0) },
            new KlinikCalismaSaati { Id = 6, KlinikId = 1, Gun = DayOfWeek.Saturday, Acilis = new TimeSpan(10, 0, 0), Kapanis = new TimeSpan(16, 0, 0) },
            // Adapazarı: Pazartesi-Cuma 08:30-17:30, Cumartesi 10:00-14:00
            new KlinikCalismaSaati { Id = 7, KlinikId = 2, Gun = DayOfWeek.Monday, Acilis = new TimeSpan(8, 30, 0), Kapanis = new TimeSpan(17, 30, 0) },
            new KlinikCalismaSaati { Id = 8, KlinikId = 2, Gun = DayOfWeek.Tuesday, Acilis = new TimeSpan(8, 30, 0), Kapanis = new TimeSpan(17, 30, 0) },
            new KlinikCalismaSaati { Id = 9, KlinikId = 2, Gun = DayOfWeek.Wednesday, Acilis = new TimeSpan(8, 30, 0), Kapanis = new TimeSpan(17, 30, 0) },
            new KlinikCalismaSaati { Id = 10, KlinikId = 2, Gun = DayOfWeek.Thursday, Acilis = new TimeSpan(8, 30, 0), Kapanis = new TimeSpan(17, 30, 0) },
            new KlinikCalismaSaati { Id = 11, KlinikId = 2, Gun = DayOfWeek.Friday, Acilis = new TimeSpan(8, 30, 0), Kapanis = new TimeSpan(17, 30, 0) },
            new KlinikCalismaSaati { Id = 12, KlinikId = 2, Gun = DayOfWeek.Saturday, Acilis = new TimeSpan(10, 0, 0), Kapanis = new TimeSpan(14, 0, 0) });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, KlinikId = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750m, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 2, KlinikId = 1, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500m, Aciklama = "Aşı bedeli hariç uygulama ücreti" },
            new Hizmet { Id = 3, KlinikId = 1, Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 4500m, Aciklama = "Operasyon ve bakım" },
            new Hizmet { Id = 4, KlinikId = 1, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2500m, Aciklama = "Diş taşı temizliği" },
            new Hizmet { Id = 5, KlinikId = 1, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900m, Aciklama = "Tüy kesimi, tırnak, kulak temizliği" },
            new Hizmet { Id = 6, KlinikId = 1, Ad = "Kontrol Muayenesi", SureDakika = 20, Ucret = 400m, Aciklama = "Tedavi sonrası kontrol" },
            // Adapazarı şubesinin hizmetleri (fiyatları farklı olabilir)
            new Hizmet { Id = 7, KlinikId = 2, Ad = "Genel Muayene", SureDakika = 30, Ucret = 700m, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 8, KlinikId = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 450m, Aciklama = "Aşı bedeli hariç uygulama ücreti" },
            new Hizmet { Id = 9, KlinikId = 2, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 850m, Aciklama = "Tüy kesimi, tırnak, kulak temizliği" },
            new Hizmet { Id = 10, KlinikId = 2, Ad = "Kontrol Muayenesi", SureDakika = 20, Ucret = 350m, Aciklama = "Tedavi sonrası kontrol" });

        modelBuilder.Entity<UzmanlikAlani>().HasData(
            new UzmanlikAlani { Id = 1, Ad = "Küçük Hayvan" },
            new UzmanlikAlani { Id = 2, Ad = "Egzotik Hayvan" },
            new UzmanlikAlani { Id = 3, Ad = "Cerrahi" },
            new UzmanlikAlani { Id = 4, Ad = "Dermatoloji" },
            new UzmanlikAlani { Id = 5, Ad = "İç Hastalıkları" });
    }
}