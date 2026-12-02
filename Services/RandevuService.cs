namespace VetKlinik.Services;

public interface IRandevuService
{
    Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateTime tarih);
    Task<RandevuSonuc> OlusturAsync(Kullanici u, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic);
    Task<RandevuSonuc> GuncelleAsync(int id, Kullanici u, int veterinerId, DateTime baslangic);
    Task<List<RandevuDto>> ListeleAsync(Kullanici u);
    Task<RandevuDto?> GetirAsync(int id, Kullanici u);
    Task<RandevuSonuc> DurumDegistirAsync(int id, Kullanici u, bool onayla);
    Task<RandevuSonuc> NotGirAsync(int id, Kullanici u, string not);
    Task<RandevuSonuc> SilAsync(int id, Kullanici u);
    Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis);
}

// TÜM randevu iş kuralları burada: MVC, REST API ve MCP aynı servisi kullanır
public class RandevuService : IRandevuService
{
    private const int SlotAdimDakika = 30;
    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db) => _db = db;

    private static bool Cakisir(DateTime b1, DateTime s1, DateTime b2, DateTime s2) => b1 < s2 && s1 > b2;
    private static RandevuSonuc Hata(string mesaj) => new(false, mesaj);

    private static RandevuDto ToDto(Randevu r) => new(r.Id, r.EvcilHayvanId, r.HizmetId, r.EvcilHayvan.Ad,
        r.Hizmet.Ad, r.Veteriner.AdSoyad, r.Baslangic, r.SureDakika, r.Ucret, r.Durum.ToString(), r.MuayeneNotu);

    // Kullanıcının erişebileceği randevular (başkasının randevusuna asla erişilemez)
    private IQueryable<Randevu> Erisilebilir(Kullanici u)
    {
        IQueryable<Randevu> q = _db.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner);
        if (u.Admin) return q;
        if (u.Veteriner) return q.Where(r => r.Veteriner.UserId == u.Id);
        return q.Where(r => r.EvcilHayvan.SahipId == u.Id);
    }

    private async Task<Randevu?> TakipliGetirAsync(int id, Kullanici u)
    {
        var erisim = await Erisilebilir(u).AnyAsync(r => r.Id == id);
        return erisim ? await _db.Randevular.FindAsync(id) : null;
    }

    public async Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateTime tarih)
    {
        var sonuc = new List<UygunSaatDto>();
        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return sonuc;

        var gunBas = tarih.Date;
        var gunSon = gunBas.AddDays(1);

        // Bu hizmeti veren veterinerler ve müsaitlikleri
        var veterinerler = await _db.Veterinerler
            .Where(v => v.KlinikId == hizmet.KlinikId && v.Hizmetler.Any(vh => vh.HizmetId == hizmetId))
            .Include(v => v.Musaitlikler)
            .ToListAsync();
        var vetIdler = veterinerler.Select(v => v.Id).ToList();

        // O gün dolu olan randevular (reddedilenler hariç)
        var randevular = await _db.Randevular
            .Where(r => vetIdler.Contains(r.VeterinerId) && r.Durum != RandevuDurumu.Reddedildi
                        && r.Baslangic >= gunBas && r.Baslangic < gunSon)
            .ToListAsync();

        foreach (var vet in veterinerler)
        {
            foreach (var m in vet.Musaitlikler.Where(x => x.Gun == gunBas.DayOfWeek))
            {
                // Hem veterinerin müsaitliği hem kliniğin çalışma saati içinde kal
                var bas = m.Baslangic > hizmet.Klinik.AcilisSaati ? m.Baslangic : hizmet.Klinik.AcilisSaati;
                var bit = m.Bitis < hizmet.Klinik.KapanisSaati ? m.Bitis : hizmet.Klinik.KapanisSaati;
                var aralikSonu = gunBas + bit.ToTimeSpan();

                for (var t = gunBas + bas.ToTimeSpan(); t.AddMinutes(hizmet.SureDakika) <= aralikSonu; t = t.AddMinutes(SlotAdimDakika))
                {
                    var slotBas = t;
                    var slotSon = t.AddMinutes(hizmet.SureDakika);
                    if (slotBas <= DateTime.Now) continue;

                    var dolu = randevular.Any(r => r.VeterinerId == vet.Id && Cakisir(r.Baslangic, r.Bitis, slotBas, slotSon));
                    if (!dolu) sonuc.Add(new UygunSaatDto(vet.Id, vet.AdSoyad, slotBas, slotSon));
                }
            }
        }
        return sonuc.OrderBy(x => x.Baslangic).ThenBy(x => x.VeterinerAdi).ToList();
    }

    // Randevu uygunluğunu kontrol eder; sorun varsa nedenini Türkçe döndürür, yoksa null
    private async Task<string?> DogrulaAsync(Veteriner? vet, Hizmet hizmet, int hayvanId, DateTime baslangic, int haricRandevuId)
    {
        if (vet == null) return "Veteriner bulunamadı.";
        if (vet.KlinikId != hizmet.KlinikId || !vet.Hizmetler.Any(vh => vh.HizmetId == hizmet.Id))
            return "Seçilen veteriner bu hizmeti vermiyor.";
        if (baslangic <= DateTime.Now) return "Geçmiş bir zamana randevu alınamaz.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date) return "Randevu gün sınırını aşıyor.";

        var saat = TimeOnly.FromDateTime(baslangic);
        var bitisSaat = TimeOnly.FromDateTime(bitis);
        if (saat < hizmet.Klinik.AcilisSaati || bitisSaat > hizmet.Klinik.KapanisSaati)
            return $"Klinik çalışma saatleri {hizmet.Klinik.AcilisSaati:HH:mm}-{hizmet.Klinik.KapanisSaati:HH:mm} arasındadır; " +
                   $"{hizmet.Ad} hizmeti {hizmet.SureDakika} dk sürdüğü için bu saate sığmıyor.";

        if (!vet.Musaitlikler.Any(m => m.Gun == baslangic.DayOfWeek && m.Baslangic <= saat && m.Bitis >= bitisSaat))
            return $"{vet.AdSoyad} bu gün ve saat aralığında ({saat:HH:mm}-{bitisSaat:HH:mm}) müsait değil.";

        // Aynı gün içindeki veteriner VEYA aynı hayvan randevularıyla çakışma (hizmet süresi dahil)
        var gunBas = baslangic.Date;
        var gunSon = gunBas.AddDays(1);
        var gunRandevulari = await _db.Randevular
            .Where(r => r.Id != haricRandevuId && r.Durum != RandevuDurumu.Reddedildi
                        && r.Baslangic >= gunBas && r.Baslangic < gunSon
                        && (r.VeterinerId == vet.Id || r.EvcilHayvanId == hayvanId))
            .ToListAsync();

        foreach (var r in gunRandevulari)
        {
            if (!Cakisir(r.Baslangic, r.Bitis, baslangic, bitis)) continue;
            return r.VeterinerId == vet.Id
                ? $"{vet.AdSoyad} {r.Baslangic:HH:mm}-{r.Bitis:HH:mm} aralığında başka bir randevuya sahip."
                : $"Evcil hayvanın aynı saatlerde ({r.Baslangic:HH:mm}-{r.Bitis:HH:mm}) başka bir randevusu var.";
        }
        return null;
    }

    private Task<Veteriner?> VeterinerGetirAsync(int id) =>
        _db.Veterinerler.Include(v => v.Hizmetler).Include(v => v.Musaitlikler).FirstOrDefaultAsync(v => v.Id == id);

    public async Task<RandevuSonuc> OlusturAsync(Kullanici u, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        if (u.Veteriner) return Hata("Veteriner hesabıyla randevu oluşturulamaz.");

        // Üye yalnızca KENDİ hayvanı için randevu alabilir
        var hayvan = await _db.SahipOlunanHayvanlar(u).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null) return Hata("Evcil hayvan bulunamadı veya size ait değil.");

        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null) return Hata("Hizmet bulunamadı.");

        var vet = await VeterinerGetirAsync(veterinerId);
        var hata = await DogrulaAsync(vet, hizmet, hayvanId, baslangic, 0);
        if (hata != null) return Hata(hata);

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvanId, HizmetId = hizmetId, VeterinerId = veterinerId,
            Baslangic = baslangic, SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return new RandevuSonuc(true, "Randevu oluşturuldu, onay bekleniyor.", randevu.Id);
    }

    public async Task<RandevuSonuc> GuncelleAsync(int id, Kullanici u, int veterinerId, DateTime baslangic)
    {
        if (u.Veteriner) return Hata("Bu işlem için yetkiniz yok.");
        var r = await TakipliGetirAsync(id, u);
        if (r == null) return Hata("Randevu bulunamadı.");
        if (r.Durum != RandevuDurumu.Bekliyor) return Hata("Yalnızca 'Bekliyor' durumundaki randevular değiştirilebilir.");

        var hizmet = await _db.Hizmetler.Include(h => h.Klinik).FirstAsync(h => h.Id == r.HizmetId);
        var vet = await VeterinerGetirAsync(veterinerId);
        var hata = await DogrulaAsync(vet, hizmet, r.EvcilHayvanId, baslangic, r.Id);
        if (hata != null) return Hata(hata);

        r.VeterinerId = veterinerId;
        r.Baslangic = baslangic;
        r.SureDakika = hizmet.SureDakika;
        r.Ucret = hizmet.Ucret;
        await _db.SaveChangesAsync();
        return new RandevuSonuc(true, "Randevu güncellendi.", r.Id);
    }

    public async Task<List<RandevuDto>> ListeleAsync(Kullanici u)
    {
        var liste = await Erisilebilir(u).OrderByDescending(r => r.Baslangic).ToListAsync();
        return liste.Select(ToDto).ToList();
    }

    public async Task<RandevuDto?> GetirAsync(int id, Kullanici u)
    {
        var r = await Erisilebilir(u).FirstOrDefaultAsync(x => x.Id == id);
        return r == null ? null : ToDto(r);
    }

    public async Task<RandevuSonuc> DurumDegistirAsync(int id, Kullanici u, bool onayla)
    {
        if (!u.Admin && !u.Veteriner) return Hata("Bu işlem için yetkiniz yok.");
        var r = await TakipliGetirAsync(id, u);   // veteriner yalnızca kendi randevularını görür
        if (r == null) return Hata("Randevu bulunamadı.");
        if (r.Durum != RandevuDurumu.Bekliyor) return Hata("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");

        r.Durum = onayla ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi;
        await _db.SaveChangesAsync();
        return new RandevuSonuc(true, onayla ? "Randevu onaylandı." : "Randevu reddedildi.", r.Id);
    }

    public async Task<RandevuSonuc> NotGirAsync(int id, Kullanici u, string not)
    {
        if (!u.Admin && !u.Veteriner) return Hata("Muayene notunu yalnızca veteriner veya admin girebilir.");
        not = (not ?? "").Trim();
        if (not.Length == 0) return Hata("Muayene notu boş olamaz.");
        if (not.Length > 2000) return Hata("Muayene notu en fazla 2000 karakter olabilir.");

        var r = await TakipliGetirAsync(id, u);
        if (r == null) return Hata("Randevu bulunamadı.");
        if (r.Durum != RandevuDurumu.Onaylandi && r.Durum != RandevuDurumu.Tamamlandi)
            return Hata("Muayene notu yalnızca onaylanmış randevulara girilebilir.");

        r.MuayeneNotu = not;
        r.Durum = RandevuDurumu.Tamamlandi;   // not girilince randevu tamamlanmış sayılır
        await _db.SaveChangesAsync();
        return new RandevuSonuc(true, "Muayene notu kaydedildi, randevu tamamlandı.", r.Id);
    }

    public async Task<RandevuSonuc> SilAsync(int id, Kullanici u)
    {
        if (u.Veteriner) return Hata("Bu işlem için yetkiniz yok.");
        var r = await TakipliGetirAsync(id, u);
        if (r == null) return Hata("Randevu bulunamadı.");
        if (!u.Admin && r.Durum != RandevuDurumu.Bekliyor) return Hata("Yalnızca bekleyen randevular iptal edilebilir.");

        _db.Randevular.Remove(r);
        await _db.SaveChangesAsync();
        return new RandevuSonuc(true, "Randevu silindi.");
    }

    public async Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateTime? baslangic, DateTime? bitis)
    {
        // Ciro = onaylanmış ve tamamlanmış randevuların ücreti
        var q = _db.Randevular.Include(r => r.Hizmet)
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);
        if (baslangic.HasValue) q = q.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis.HasValue) q = q.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));

        // SQLite decimal toplamını desteklemediği için gruplama bellekte yapılır
        var liste = await q.ToListAsync();
        return liste.GroupBy(r => r.Hizmet.Ad)
            .Select(g => new HizmetRaporDto(g.Key, g.Count(), g.Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro).ToList();
    }
}

0
