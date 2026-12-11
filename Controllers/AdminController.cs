using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;
    private readonly IRandevuService _randevu;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> um, IRandevuService randevu)
    {
        _db = db; _um = um; _randevu = randevu;
    }

    public async Task<IActionResult> Index()
    {
        var tumRandevular = await _randevu.ListeleAsync(User.ToKullanici());
        var vm = new AdminVm
        {
            KlinikSayisi = await _db.Klinikler.CountAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            UyeSayisi = (await _um.GetUsersInRoleAsync(Roller.Uye)).Count,
            Bekleyenler = tumRandevular.Where(r => r.Durum == nameof(RandevuDurumu.Bekliyor)).OrderBy(r => r.Baslangic).ToList(),
            Rapor = await _randevu.HizmetRaporuAsync(null, null)
        };

        var kullanicilar = await _db.Users.OrderBy(u => u.Email).Take(100).ToListAsync();
        foreach (var u in kullanicilar)
            vm.Kullanicilar.Add(new KullaniciSatir
            {
                AdSoyad = u.AdSoyad,
                Email = u.Email ?? "",
                Roller = string.Join(", ", await _um.GetRolesAsync(u))
            });
        return View(vm);
    }
}
