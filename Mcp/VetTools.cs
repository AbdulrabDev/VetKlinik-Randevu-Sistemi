using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;

namespace VetKlinik.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar.
// Hepsi MVC ve REST API ile AYNI servis katmanını kullanır; yalnızca token sahibinin verisini döndürür.
[McpServerToolType]
public class VetTools
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IRandevuService _randevu;
    private readonly IAsiService _asi;
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;

    public VetTools(IRandevuService randevu, IAsiService asi, ApplicationDbContext db, IHttpContextAccessor http)
    {
        _randevu = randevu;
        _asi = asi;
        _db = db;
        _http = http;
    }

    private Kullanici Kul() => _http.HttpContext!.User.ToKullanici();

    [McpServerTool(Name = "hizmetleri_listele"),
     Description("Kliniğin sunduğu hizmetleri (id, ad, süre dakika, ücret TL) listeler. Randevu için hizmetId buradan alınır.")]
    public async Task<string> HizmetleriListele()
    {
        var liste = await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
        return JsonSerializer.Serialize(
            liste.Select(h => new { h.Id, h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret, Klinik = h.Klinik.Ad }), Json);
    }

    [McpServerTool(Name = "uygun_saatler"),
     Description("Belirli bir hizmet ve tarih için o gün boş olan veteriner hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet id değeri (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-03")] string tarih)
    {
        if (!DateTime.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            return "Tarih biçimi geçersiz. yyyy-MM-dd biçiminde yazın.";

        var saatler = await _randevu.UygunSaatlerAsync(hizmetId, t);
        if (saatler.Count == 0) return "Bu hizmet ve tarih için uygun saat bulunamadı.";

        var gruplu = saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new { g.Key.VeterinerId, Veteriner = g.Key.VeterinerAdi, Saatler = g.Select(s => s.Baslangic.ToString("HH:mm")).ToList() });
        return JsonSerializer.Serialize(gruplu, Json);
    }

    [McpServerTool(Name = "asi_takvimi"),
     Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner. Örnek soru: Pamuk'un bir sonraki aşısı ne zaman?")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı")] string hayvanAdi)
    {
        var takvim = await _asi.TakvimByAdAsync(Kul().Id, hayvanAdi);
        if (takvim == null) return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";
        return JsonSerializer.Serialize(takvim, Json);
    }

    [McpServerTool(Name = "randevularim"),
     Description("Kullanıcının mevcut randevularını (durumlarıyla birlikte) listeler.")]
    public async Task<string> Randevularim()
    {
        var liste = await _randevu.ListeleAsync(Kul());
        return liste.Count == 0 ? "Hiç randevunuz yok." : JsonSerializer.Serialize(liste, Json);
    }

    // VERİ YAZAN araç
    [McpServerTool(Name = "randevu_olustur"),
     Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Çakışma veya uygunsuzluk varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id değeri")] int hizmetId,
        [Description("Veteriner id değeri (uygun_saatler aracından alınır)")] int veterinerId,
        [Description("Randevu tarih ve saati, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-03 10:30")] string tarihSaat)
    {
        var kul = Kul();
        if (!DateTime.TryParse(tarihSaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            return "Tarih/saat biçimi geçersiz. yyyy-MM-dd HH:mm biçiminde yazın.";

        var hayvan = await _asi.HayvanBulAsync(kul.Id, hayvanAdi);
        if (hayvan == null) return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        var sonuc = await _randevu.OlusturAsync(kul, hayvan.Id, hizmetId, veterinerId, t);
        return sonuc.Basarili
            ? $"{sonuc.Mesaj} Randevu no: {sonuc.RandevuId}"
            : $"Randevu oluşturulamadı: {sonuc.Mesaj}";
    }
}
