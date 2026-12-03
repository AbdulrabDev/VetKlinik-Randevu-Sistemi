using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında roller, admin hesabı ve örnek veriler oluşturulur
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleMgr.RoleExistsAsync(rol))
                await roleMgr.CreateAsync(new IdentityRole(rol));

        // Ödev gereği admin: ogrencinumarasi@sakarya.edu.tr / sau (appsettings.json'dan okunur)
        await KullaniciOlustur(userMgr, config["Seed:AdminEmail"] ?? "admin@sakarya.edu.tr",
            "Sistem Yöneticisi", config["Seed:AdminPassword"] ?? "sau", Roller.Admin);

        if (await db.Klinikler.AnyAsync()) return;

        // ---- Örnek klinik ve hizmetler ----
        var klinik = new Klinik
        {
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "02640000000",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        };
        db.Klinikler.Add(klinik);

        var muayene = new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500, Klinik = klinik };
        var asi = new Hizmet { Ad = "Aşı", SureDakika = 20, Ucret = 350, Klinik = klinik };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 2500, Klinik = klinik };
        var dis = new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1200, Klinik = klinik };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 600, Klinik = klinik };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras);

        // ---- Veterinerler ----
        var vetUser1 = await KullaniciOlustur(userMgr, "ayse@vetklinik.com", "Dr. Ayşe Demir", "vet123", Roller.Veteriner);
        var vetUser2 = await KullaniciOlustur(userMgr, "mehmet@vetklinik.com", "Dr. Mehmet Kaya", "vet123", Roller.Veteriner);

        var vet1 = new Veteriner { AdSoyad = "Dr. Ayşe Demir", Uzmanlik = "Küçük hayvan, dermatoloji", Klinik = klinik, UserId = vetUser1.Id };
        var vet2 = new Veteriner { AdSoyad = "Dr. Mehmet Kaya", Uzmanlik = "Egzotik hayvan, cerrahi", Klinik = klinik, UserId = vetUser2.Id };
        foreach (var h in new[] { muayene, asi, tiras })
            vet1.Hizmetler.Add(new VeterinerHizmet { Hizmet = h });
        foreach (var h in new[] { muayene, asi, kisir, dis })
            vet2.Hizmetler.Add(new VeterinerHizmet { Hizmet = h });

        // Pazartesi-Cuma müsaitlik
        for (var g = DayOfWeek.Monday; g <= DayOfWeek.Friday; g++)
        {
            vet1.Musaitlikler.Add(new Musaitlik { Gun = g, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });
            vet2.Musaitlikler.Add(new Musaitlik { Gun = g, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(18, 0) });
        }
        db.Veterinerler.AddRange(vet1, vet2);

        // ---- Örnek üye ve evcil hayvan ----
        var uye = await KullaniciOlustur(userMgr, "uye@vetklinik.com", "Örnek Üye", "uye123", Roller.Uye);
        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "British Shorthair",
            DogumTarihi = DateTime.Today.AddYears(-3), Kilo = 4.2, SahipId = uye.Id
        };
        pamuk.AsiKayitlari.Add(new AsiKaydi
        {
            AsiAdi = "Karma Aşı",
            YapilmaTarihi = DateTime.Today.AddMonths(-11),
            SonrakiDozTarihi = DateTime.Today.AddDays(20)
        });
        db.EvcilHayvanlar.Add(pamuk);

        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> KullaniciOlustur(UserManager<ApplicationUser> um, string email, string adSoyad, string sifre, string rol)
    {
        var user = await um.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true };
        var sonuc = await um.CreateAsync(user, sifre);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException("Kullanıcı oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(user, rol);
        return user;
    }
}
