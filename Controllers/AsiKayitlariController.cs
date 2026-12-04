namespace VetKlinik.Controllers;

[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly ApplicationDbContext _db;
    public AsiKayitlariController(ApplicationDbContext db) => _db = db;

    private Task<bool> ErisimVarMi(int hayvanId) =>
        _db.ErisilebilirHayvanlar(User.ToKullanici()).AnyAsync(h => h.Id == hayvanId);

    public async Task<IActionResult> Index(int hayvanId)
    {
        var h = await _db.ErisilebilirHayvanlar(User.ToKullanici()).Include(x => x.AsiKayitlari)
            .FirstOrDefaultAsync(x => x.Id == hayvanId);
        return h == null ? NotFound() : View(h);
    }

    public async Task<IActionResult> Create(int hayvanId)
    {
        if (!await ErisimVarMi(hayvanId)) return NotFound();
        return View("Form", new AsiKaydi { EvcilHayvanId = hayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
    {
        if (!await ErisimVarMi(model.EvcilHayvanId)) return NotFound();
        Dogrula(model);
        if (!ModelState.IsValid) return View("Form", model);

        _db.AsiKayitlari.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var a = await _db.AsiKayitlari.FindAsync(id);
        if (a == null || !await ErisimVarMi(a.EvcilHayvanId)) return NotFound();
        return View("Form", a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
    {
        var a = await _db.AsiKayitlari.FindAsync(model.Id);
        if (a == null || !await ErisimVarMi(a.EvcilHayvanId)) return NotFound();

        model.EvcilHayvanId = a.EvcilHayvanId;   // hayvan değiştirilemez
        Dogrula(model);
        if (!ModelState.IsValid) return View("Form", model);

        a.AsiAdi = model.AsiAdi;
        a.YapilmaTarihi = model.YapilmaTarihi;
        a.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = a.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.AsiKayitlari.FindAsync(id);
        if (a == null || !await ErisimVarMi(a.EvcilHayvanId)) return NotFound();
        _db.AsiKayitlari.Remove(a);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { hayvanId = a.EvcilHayvanId });
    }

    private void Dogrula(AsiKaydi m)
    {
        if (m.YapilmaTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(m.YapilmaTarihi), "Yapılma tarihi gelecekte olamaz.");
        if (m.SonrakiDozTarihi.HasValue && m.SonrakiDozTarihi.Value.Date <= m.YapilmaTarihi.Date)
            ModelState.AddModelError(nameof(m.SonrakiDozTarihi), "Sonraki doz tarihi yapılma tarihinden sonra olmalıdır.");
    }
}
