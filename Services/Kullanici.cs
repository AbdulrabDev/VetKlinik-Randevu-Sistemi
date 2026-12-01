namespace VetKlinik.Services;

public record Kullanici(string Id, bool Admin, bool Veteriner);
public record RandevuSonuc(bool Basarili, string Mesaj, int? RandevuId = null);

public static class KullaniciExtensions
{
    public static Kullanici ToKullanici(this ClaimsPrincipal u) =>
        new(u.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", u.IsInRole(Roller.Admin), u.IsInRole(Roller.Veteriner));

    // Kullanıcının GÖREBİLECEĞİ hayvanlar: admin hepsini, veteriner kendi randevusu olanları, üye yalnızca kendininkini
    public static IQueryable<EvcilHayvan> ErisilebilirHayvanlar(this ApplicationDbContext db, Kullanici u)
    {
        IQueryable<EvcilHayvan> q = db.EvcilHayvanlar;
        if (u.Admin) return q;
        if (u.Veteriner) return q.Where(h => h.Randevular.Any(r => r.Veteriner.UserId == u.Id));
        return q.Where(h => h.SahipId == u.Id);
    }

    // Kullanıcının SAHİBİ olduğu hayvanlar (düzenleme/silme için): admin hepsi, diğerleri kendi hayvanları
    public static IQueryable<EvcilHayvan> SahipOlunanHayvanlar(this ApplicationDbContext db, Kullanici u)
    {
        IQueryable<EvcilHayvan> q = db.EvcilHayvanlar;
        return u.Admin ? q : q.Where(h => h.SahipId == u.Id);
    }
}
