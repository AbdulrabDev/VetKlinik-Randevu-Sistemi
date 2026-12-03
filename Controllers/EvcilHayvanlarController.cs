namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanlarController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db; _env = env;
    }

    public async Task<IActionResult> Index() =>
        View(await _db.ErisilebilirHayvanlar(User.ToKullanici()).Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync());

    // Başkasının hayvanı id değiştirilerek görülemez: erişilemiyorsa 404
    public async Task<IActionResult> Details(int id)
    {
        var h = await _db.ErisilebilirHayvanlar(User.ToKullanici())
            .Include(x => x.Sahip).Include(x => x.AsiKayitlari)
            .Include(x => x.Randevular).ThenInclude(r => r.Hizmet)
            .Include(x => x.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(x => x.Id == id);
        return h == null ? NotFound() : View(h);
    }

    private async Task SahipleriYukle(string? secili = null)
    {
        if (User.IsInRole(Roller.Admin))
            ViewBag.Sahipler = new SelectList(await _db.Users.OrderBy(u => u.AdSoyad).ToListAsync(), "Id", "AdSoyad", secili);
    }

    private async Task<string?> FotoKaydet(IFormFile? foto)
    {
        if (foto == null || foto.Length == 0) return null;
        var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti) || foto.Length > 2 * 1024 * 1024)
        {
            ModelState.AddModelError("Foto", "En fazla 2 MB olan jpg, png, gif veya webp dosyası yükleyebilirsiniz.");
            return null;
        }
        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;   // kullanıcının dosya adı kullanılmaz
        await using var fs = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await foto.CopyToAsync(fs);
        return "/uploads/" + dosyaAdi;
    }

    private void FotoSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tam = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(yol));
        if (System.IO.File.Exists(tam)) System.IO.File.Delete(tam);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create()
    {
        await SahipleriYukle();
        return View("Form", new EvcilHayvan());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan model, IFormFile? foto)
    {
        var u = User.ToKullanici();
        if (!u.Admin) model.SahipId = u.Id;   // üye hayvanı daima kendi adına kaydeder
        else if (string.IsNullOrEmpty(model.SahipId)) ModelState.AddModelError(nameof(model.SahipId), "Sahip seçiniz.");
        if (model.DogumTarihi.Date > DateTime.Today) ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        var fotoYolu = await FotoKaydet(foto);
        if (!ModelState.IsValid)
        {
            FotoSil(fotoYolu);
            await SahipleriYukle(model.SahipId);
            return View("Form", model);
        }
        model.FotoYolu = fotoYolu;
        _db.EvcilHayvanlar.Add(model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var h = await _db.SahipOlunanHayvanlar(User.ToKullanici()).FirstOrDefaultAsync(x => x.Id == id);
        if (h == null) return NotFound();
        await SahipleriYukle(h.SahipId);
        return View("Form", h);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit([Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] EvcilHayvan model, IFormFile? foto)
    {
        var u = User.ToKullanici();
        var h = await _db.SahipOlunanHayvanlar(u).FirstOrDefaultAsync(x => x.Id == model.Id);
        if (h == null) return NotFound();

        if (model.DogumTarihi.Date > DateTime.Today) ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        var yeniFoto = await FotoKaydet(foto);
        if (!ModelState.IsValid)
        {
            FotoSil(yeniFoto);
            model.FotoYolu = h.FotoYolu;
            await SahipleriYukle(model.SahipId);
            return View("Form", model);
        }

        h.Ad = model.Ad; h.Tur = model.Tur; h.Irk = model.Irk; h.DogumTarihi = model.DogumTarihi; h.Kilo = model.Kilo;
        if (u.Admin && !string.IsNullOrEmpty(model.SahipId)) h.SahipId = model.SahipId;
        if (yeniFoto != null) { FotoSil(h.FotoYolu); h.FotoYolu = yeniFoto; }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var h = await _db.SahipOlunanHayvanlar(User.ToKullanici()).FirstOrDefaultAsync(x => x.Id == id);
        if (h == null) return NotFound();
        FotoSil(h.FotoYolu);
        _db.EvcilHayvanlar.Remove(h);   // aşı kayıtları ve randevuları ile birlikte silinir
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}
