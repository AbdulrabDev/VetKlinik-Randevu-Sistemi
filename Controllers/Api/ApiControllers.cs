using Microsoft.AspNetCore.Identity;
using VetKlinik.Mcp;

namespace VetKlinik.Controllers.Api;

public static class ApiAuth
{
    // Tarayıcı oturumu (cookie) VEYA "Authorization: Bearer <MCP token>" ile erişilebilir
public const string Semalar = "Identity.Application," + McpTokenHandler.SemaAdi;}

[ApiController, Route("api/veterinerler"), Authorize(AuthenticationSchemes = ApiAuth.Semalar)]
public class VeterinerlerApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _svc;

    public VeterinerlerApiController(ApplicationDbContext db, IRandevuService svc)
    {
        _db = db; _svc = svc;
    }

    // GET /api/veterinerler?uzmanlik=cerrahi
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik)
    {
        var q = _db.Veterinerler.AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            q = q.Where(v => v.Uzmanlik.Contains(uzmanlik));   // LINQ ile filtreleme

        var ham = await q.OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad, v.Uzmanlik, Klinik = v.Klinik.Ad, Hizmetler = v.Hizmetler.Select(h => h.Hizmet.Ad).ToList() })
            .ToListAsync();

        return Ok(ham.Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Uzmanlik, v.Klinik, v.Hizmetler)).ToList());
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-03
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (hizmetId <= 0 || tarih == default)
            return BadRequest(new { hata = "hizmetId ve tarih (yyyy-MM-dd) zorunludur." });
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { hata = "Hizmet bulunamadı." });

        var saatler = await _svc.UygunSaatlerAsync(hizmetId, tarih);
        var sonuc = saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunVeterinerDto(g.Key.VeterinerId, g.Key.VeterinerAdi, g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()))
            .ToList();
        return Ok(sonuc);
    }
}

[ApiController, Route("api/evcilhayvanlar"), Authorize(AuthenticationSchemes = ApiAuth.Semalar)]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IAsiService _asi;

    public EvcilHayvanlarApiController(ApplicationDbContext db, IAsiService asi)
    {
        _db = db; _asi = asi;
    }

    // GET /api/evcilhayvanlar/1/asi-gecmisi  -> geçmiş + yaklaşan aşılar
    [HttpGet("{id:int}/asi-gecmisi")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiGecmisi(int id)
    {
        // Başkasının hayvanı için 404 döner (yetkisiz erişim engellenir)
        if (!await _db.ErisilebilirHayvanlar(User.ToKullanici()).AnyAsync(h => h.Id == id))
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });

        var takvim = await _asi.TakvimByIdAsync(id);
        return takvim == null ? NotFound() : Ok(takvim);
    }
}

[ApiController, Route("api/randevular"), Authorize(AuthenticationSchemes = ApiAuth.Semalar)]
public class RandevularApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IRandevuService _svc;

    public RandevularApiController(ApplicationDbContext db, IRandevuService svc)
    {
        _db = db; _svc = svc;
    }

    // GET /api/randevular  -> kullanıcının kendi randevuları
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele() => Ok(await _svc.ListeleAsync(User.ToKullanici()));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await _svc.GetirAsync(id, User.ToKullanici());
        return r == null ? NotFound(new { hata = "Randevu bulunamadı." }) : Ok(r);
    }

    // GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-03
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (hizmetId <= 0 || tarih == default)
            return BadRequest(new { hata = "hizmetId ve tarih (yyyy-MM-dd) zorunludur." });
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { hata = "Hizmet bulunamadı." });
        return Ok(await _svc.UygunSaatlerAsync(hizmetId, tarih));
    }

    // POST /api/randevular  -> 201 Created | 400 Bad Request
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        var s = await _svc.OlusturAsync(User.ToKullanici(), dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Baslangic);
        if (!s.Basarili) return BadRequest(new { hata = s.Mesaj });

        var yeni = await _svc.GetirAsync(s.RandevuId!.Value, User.ToKullanici());
        return CreatedAtAction(nameof(Getir), new { id = s.RandevuId }, yeni);
    }
}

[ApiController, Route("api/raporlar"), Authorize(Roles = Roller.Admin, AuthenticationSchemes = ApiAuth.Semalar)]
public class RaporlarApiController : ControllerBase
{
    private readonly IRandevuService _svc;
    public RaporlarApiController(IRandevuService svc) => _svc = svc;

    // GET /api/raporlar/hizmet-bazli?baslangic=2026-01-01&bitis=2026-12-31
    [HttpGet("hizmet-bazli")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetBazli([FromQuery] DateTime? baslangic, [FromQuery] DateTime? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new { hata = "bitis tarihi baslangic tarihinden önce olamaz." });
        return Ok(await _svc.HizmetRaporuAsync(baslangic, bitis));
    }
}
