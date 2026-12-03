using System.Globalization;

namespace VetKlinik.Services;

public interface IAsiService
{
    Task<AsiTakvimiDto?> TakvimByIdAsync(int hayvanId);
    Task<AsiTakvimiDto?> TakvimByAdAsync(string sahipId, string hayvanAdi);
    Task<EvcilHayvan?> HayvanBulAsync(string sahipId, string hayvanAdi);
}

public class AsiService : IAsiService
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly ApplicationDbContext _db;

    public AsiService(ApplicationDbContext db) => _db = db;

    private static AsiDto ToDto(AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi);

    private static AsiTakvimiDto Olustur(EvcilHayvan h)
    {
        var bugun = DateTime.Today;
        var gecmis = h.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi).Select(ToDto).ToList();
        var yaklasan = h.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi).Select(ToDto).ToList();
        return new AsiTakvimiDto(h.Id, h.Ad, gecmis, yaklasan);
    }

    public async Task<AsiTakvimiDto?> TakvimByIdAsync(int hayvanId)
    {
        var h = await _db.EvcilHayvanlar.Include(x => x.AsiKayitlari).FirstOrDefaultAsync(x => x.Id == hayvanId);
        return h == null ? null : Olustur(h);
    }

    // Hayvan adıyla arama yalnızca o sahibin hayvanları arasında yapılır
    public async Task<EvcilHayvan?> HayvanBulAsync(string sahipId, string hayvanAdi)
    {
        var hayvanlar = await _db.EvcilHayvanlar.Include(h => h.AsiKayitlari).Where(h => h.SahipId == sahipId).ToListAsync();
        return hayvanlar.FirstOrDefault(h => string.Compare(h.Ad.Trim(), (hayvanAdi ?? "").Trim(), Tr, CompareOptions.IgnoreCase) == 0);
    }

    public async Task<AsiTakvimiDto?> TakvimByAdAsync(string sahipId, string hayvanAdi)
    {
        var h = await HayvanBulAsync(sahipId, hayvanAdi);
        return h == null ? null : Olustur(h);
    }
}
