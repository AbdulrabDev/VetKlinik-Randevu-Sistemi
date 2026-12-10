namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly IRandevuService _svc;
    private readonly ApplicationDbContext _db;

    public RandevularController(IRandevuService svc, ApplicationDbContext db)
    {
        _svc = svc; _db = db;
    }

    private void Mesaj(RandevuSonuc s) => TempData[s.Basarili ? "Basari" : "Hata"] = s.Mesaj;

    public async Task<IActionResult> Index() => View(await _svc.ListeleAsync(User.ToKullanici()));

    public async Task<IActionResult> Detay(int id)
    {
        var r = await _svc.GetirAsync(id, User.ToKullanici());
        return r == null ? NotFound() : View(r);
    }

    private async Task ListeleriYukle()
    {
        var hayvanlar = await _db.ErisilebilirHayvanlar(User.ToKullanici()).OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.Tur})" }), "Id", "Ad");
        var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} - {h.SureDakika} dk - {h.Ucret:0.##} TL" }), "Id", "Ad");
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create()
    {
        await ListeleriYukle();
        return View(new RandevuFormVm());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create(RandevuFormVm m)
    {
        if (m.Baslangic == default) ModelState.AddModelError(nameof(m.VeterinerId), "Lütfen listeden bir saat seçiniz.");
        if (ModelState.IsValid)
        {
            var s = await _svc.OlusturAsync(User.ToKullanici(), m.EvcilHayvanId, m.HizmetId, m.VeterinerId, m.Baslangic);
            if (s.Basarili) { Mesaj(s); return RedirectToAction(nameof(Detay), new { id = s.RandevuId }); }
            ModelState.AddModelError("", s.Mesaj);   // çakışma nedeni kullanıcıya gösterilir
        }
        await ListeleriYukle();
        return View(m);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _svc.GetirAsync(id, User.ToKullanici());
        if (r == null) return NotFound();
        if (r.Durum != nameof(RandevuDurumu.Bekliyor))
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular değiştirilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        return View(r);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(RandevuDuzenleVm m)
    {
        var u = User.ToKullanici();
        if (m.Baslangic == default || !ModelState.IsValid)
        {
            TempData["Hata"] = "Lütfen listeden bir saat seçiniz.";
            return RedirectToAction(nameof(Edit), new { id = m.Id });
        }
        var s = await _svc.GuncelleAsync(m.Id, u, m.VeterinerId, m.Baslangic);
        Mesaj(s);
        return s.Basarili ? RedirectToAction(nameof(Detay), new { id = m.Id }) : RedirectToAction(nameof(Edit), new { id = m.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        Mesaj(await _svc.DurumDegistirAsync(id, User.ToKullanici(), true));
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        Mesaj(await _svc.DurumDegistirAsync(id, User.ToKullanici(), false));
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NotKaydet(int id, string not)
    {
        Mesaj(await _svc.NotGirAsync(id, User.ToKullanici(), not));
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _svc.SilAsync(id, User.ToKullanici());
        Mesaj(s);
        return s.Basarili ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Detay), new { id });
    }
}
