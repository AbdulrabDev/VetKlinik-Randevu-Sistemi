using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Controllers;

[Authorize]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;

    public VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db; _um = um;
    }

    private async Task ListeleriYukle(int? klinikId = null)
    {
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", klinikId);
        ViewBag.Hizmetler = await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Klinik.Ad).ThenBy(h => h.Ad).ToListAsync();
    }

    public async Task<IActionResult> Index() =>
        View(await _db.Veterinerler.Include(v => v.Klinik).Include(v => v.Hizmetler).ThenInclude(x => x.Hizmet)
            .OrderBy(v => v.AdSoyad).ToListAsync());

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create()
    {
        await ListeleriYukle();
        return View("Form", new VeterinerFormVm());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Create(VeterinerFormVm m)
    {
        // Yeni veterinerin giriş hesabı zorunlu
        if (string.IsNullOrWhiteSpace(m.Email)) ModelState.AddModelError(nameof(m.Email), "Giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(m.Sifre)) ModelState.AddModelError(nameof(m.Sifre), "Şifre zorunludur.");
        if (!ModelState.IsValid) { await ListeleriYukle(m.KlinikId); return View("Form", m); }

        var user = new ApplicationUser { UserName = m.Email, Email = m.Email, AdSoyad = m.AdSoyad, EmailConfirmed = true };
        var sonuc = await _um.CreateAsync(user, m.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError("", e.Description);
            await ListeleriYukle(m.KlinikId);
            return View("Form", m);
        }
        await _um.AddToRoleAsync(user, Roller.Veteriner);

        var vet = new Veteriner { AdSoyad = m.AdSoyad, Uzmanlik = m.Uzmanlik, KlinikId = m.KlinikId, UserId = user.Id };
        foreach (var hid in m.HizmetIdler.Distinct())
            vet.Hizmetler.Add(new VeterinerHizmet { HizmetId = hid });
        _db.Veterinerler.Add(vet);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var v = await _db.Veterinerler.Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        await ListeleriYukle(v.KlinikId);
        return View("Form", new VeterinerFormVm
        {
            Id = v.Id, AdSoyad = v.AdSoyad, Uzmanlik = v.Uzmanlik, KlinikId = v.KlinikId,
            HizmetIdler = v.Hizmetler.Select(x => x.HizmetId).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Edit(VeterinerFormVm m)
    {
        if (!ModelState.IsValid) { await ListeleriYukle(m.KlinikId); return View("Form", m); }

        var v = await _db.Veterinerler.Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == m.Id);
        if (v == null) return NotFound();

        v.AdSoyad = m.AdSoyad;
        v.Uzmanlik = m.Uzmanlik;
        v.KlinikId = m.KlinikId;

        // Hizmet listesini fark alarak güncelle
        var secilen = m.HizmetIdler.Distinct().ToList();
        foreach (var eski in v.Hizmetler.Where(x => !secilen.Contains(x.HizmetId)).ToList())
            v.Hizmetler.Remove(eski);
        foreach (var hid in secilen.Where(id => v.Hizmetler.All(x => x.HizmetId != id)))
            v.Hizmetler.Add(new VeterinerHizmet { HizmetId = hid });

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var v = await _db.Veterinerler.FindAsync(id);
        if (v == null) return NotFound();
        try
        {
            _db.Veterinerler.Remove(v);
            await _db.SaveChangesAsync();
            if (v.UserId != null)
            {
                var user = await _um.FindByIdAsync(v.UserId);
                if (user != null) await _um.DeleteAsync(user);
            }
            TempData["Basari"] = "Veteriner silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
        }
        return RedirectToAction(nameof(Index));
    }
}
