namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KliniklerController : Controller
{
    private readonly ApplicationDbContext _db;
    public KliniklerController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync());

    public IActionResult Create() => View("Form", new Klinik());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        if (!ModelState.IsValid) return View("Form", model);

        _db.Klinikler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var k = await _db.Klinikler.FindAsync(id);
        return k == null ? NotFound() : View("Form", k);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        if (!ModelState.IsValid) return View("Form", model);
        if (!await _db.Klinikler.AnyAsync(k => k.Id == model.Id)) return NotFound();

        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var k = await _db.Klinikler.FindAsync(id);
        if (k == null) return NotFound();
        try
        {
            _db.Klinikler.Remove(k);
            await _db.SaveChangesAsync();
            TempData["Basari"] = "Klinik silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner olduğu için silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }
}
