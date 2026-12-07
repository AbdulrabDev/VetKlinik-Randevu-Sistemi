namespace VetKlinik.Controllers;

[Authorize]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _db;
    public HizmetlerController(ApplicationDbContext db) => _db = db;

    private async Task KlinikleriYukle(int? secili = null) =>
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", secili);

    public async Task<IActionResult> Index() =>
        View(await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Klinik.Ad).ThenBy(h => h.Ad).ToListAsync());

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create()
    {
        await KlinikleriYukle();
        return View("Form", new Hizmet());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret,KlinikId")] Hizmet model)
    {
        if (!ModelState.IsValid) { await KlinikleriYukle(model.KlinikId); return View("Form", model); }
        _db.Hizmetler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        if (h == null) return NotFound();
        await KlinikleriYukle(h.KlinikId);
        return View("Form", h);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit([Bind("Id,Ad,SureDakika,Ucret,KlinikId")] Hizmet model)
    {
        if (!ModelState.IsValid) { await KlinikleriYukle(model.KlinikId); return View("Form", model); }
        if (!await _db.Hizmetler.AnyAsync(h => h.Id == model.Id)) return NotFound();
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        if (h == null) return NotFound();
        try
        {
            _db.Hizmetler.Remove(h);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Hizmet silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }
}
