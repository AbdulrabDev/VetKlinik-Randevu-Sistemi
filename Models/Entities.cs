using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Sistemdeki roller
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}

public enum RandevuDurumu { Bekliyor = 0, Onaylandi = 1, Reddedildi = 2, Tamamlandi = 3 }

// Identity kullanıcısı (hayvan sahibi / veteriner / admin)
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(100)]
    public string AdSoyad { get; set; } = "";

    // MCP istemcileri için üretilen erişim anahtarının SHA-256 özeti (anahtarın kendisi saklanmaz)
    public string? McpTokenHash { get; set; }

    public ICollection<EvcilHayvan> Hayvanlar { get; set; } = new List<EvcilHayvan>();
}

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur."), StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Adres zorunludur."), StringLength(250)]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "Telefon zorunludur."), Phone(ErrorMessage = "Geçerli bir telefon giriniz."), StringLength(20)]
    public string Telefon { get; set; } = "";

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur."), StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
}

public class Veteriner
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = "";
    public string Uzmanlik { get; set; } = "";   // "Küçük hayvan, cerrahi" gibi
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;

    // Veterinerin giriş yaptığı Identity kullanıcısı
    public string? UserId { get; set; }

    public ICollection<VeterinerHizmet> Hizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
}

// Veteriner - Hizmet çoka çok ilişkisi
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
}

// Haftalık müsaitlik aralığı (ör. Pazartesi 09:00-17:00)
public class Musaitlik
{
    public int Id { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public DayOfWeek Gun { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur."), StringLength(60)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur."), StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [Required(ErrorMessage = "Irk zorunludur."), StringLength(50)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = "";

    [Display(Name = "Doğum Tarihi")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime DogumTarihi { get; set; } = DateTime.Today;

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    public string? FotoYolu { get; set; }

    public string? SahipId { get; set; }
    public ApplicationUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required(ErrorMessage = "Aşı adı zorunludur."), StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = "";

    [Display(Name = "Yapıldığı Tarih")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime YapilmaTarihi { get; set; } = DateTime.Today;

    [Display(Name = "Sonraki Doz Tarihi")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? SonrakiDozTarihi { get; set; }
}

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public DateTime Baslangic { get; set; }

    // Randevu anındaki süre ve ücret saklanır (hizmet sonradan değişse bile kayıt bozulmaz)
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    public string? MuayeneNotu { get; set; }
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;

    [NotMapped]
    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}

// Görünümlerde kullanılan Türkçe metin yardımcıları
public static class TrFormat
{
    private static readonly string[] Gunler = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
    public static string GunAdi(DayOfWeek g) => Gunler[(int)g];

    public static string DurumAdi(string d) => d switch
    {
        "Bekliyor" => "Bekliyor",
        "Onaylandi" => "Onaylandı",
        "Reddedildi" => "Reddedildi",
        "Tamamlandi" => "Tamamlandı",
        _ => d
    };

    public static string DurumRenk(string d) => d switch
    {
        "Bekliyor" => "warning",
        "Onaylandi" => "success",
        "Reddedildi" => "danger",
        "Tamamlandi" => "primary",
        _ => "secondary"
    };
}
