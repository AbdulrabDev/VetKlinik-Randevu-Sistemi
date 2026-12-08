namespace VetKlinik.Controllers;

// Veteriner müsaitlik saatleri (yalnızca admin yönetir)
[Authorize(Roles = Roller.Admin)]
public class MusaitliklerController : Controller
{
    private readonly ApplicationDbContext _db;
    public MusaitliklerController(ApplicationDbContext db) => _db = db;

    private void GunleriYukle(DayOfWeek? secili = null) =>
        ViewBag.Gunler = new SelectList(
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
                .Select(g => new { Id = (int)g, Ad = TrFormat.GunAdi(g) }), "Id", "Ad", (int?)secili);

    public async Task<IActionResult> Index(int veterinerId)
    {
        var vet = await _db.Veterinerler.FindAsync(veterinerId);
        if (vet == null) return NotFound();
        ViewBag.Veteriner = vet;
        var liste = await _db.Musaitlikler.Where(m => m.VeterinerId == veterinerId).ToListAsync();
        return View(liste.OrderBy(m => ((int)m.Gun + 6) % 7).ThenBy(m => m.Baslangic).ToList());
    }

    public async Task<IActionResult> Create(int veterinerId)
    {
        var vet = await _db.Veterinerler.FindAsync(veterinerId);
        if (vet == null) return NotFound();
        ViewBag.Veteriner = vet;
        GunleriYukle(DayOfWeek.Monday);
        return View("Form", new Musaitlik { VeterinerId = veterinerId, Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,Baslangic,Bitis")] Musaitlik model)
    {
        var vet = await _db.Veterinerler.FindAsync(model.VeterinerId);
        if (vet == null) return NotFound();
        if (model.Bitis <= model.Baslangic)
            ModelState.AddModelError(nameof(model.Bitis), "Bitiş saati başlangıçtan sonra olmalıdır.");
        if (!ModelState.IsValid)
        {
            ViewBag.Veteriner = vet;
            GunleriYukle(model.Gun);
            return View("Form", model);
        }
        _db.Musaitlikler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m == null) return NotFound();
        _db.Musaitlikler.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId = m.VeterinerId });
    }
}
