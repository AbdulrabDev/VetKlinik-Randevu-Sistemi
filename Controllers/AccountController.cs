using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using VetKlinik.Mcp;

namespace VetKlinik.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _um;
    private readonly SignInManager<ApplicationUser> _sm;
    private readonly ApplicationDbContext _db;

    public AccountController(UserManager<ApplicationUser> um, SignInManager<ApplicationUser> sm, ApplicationDbContext db)
    {
        _um = um; _sm = sm; _db = db;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm m)
    {
        if (!ModelState.IsValid) return View(m);

        var user = new ApplicationUser { UserName = m.Email, Email = m.Email, AdSoyad = m.AdSoyad, EmailConfirmed = true };
        var sonuc = await _um.CreateAsync(user, m.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await _um.AddToRoleAsync(user, Roller.Uye);   // kayıt olan herkes "Uye" rolünü alır
        await _sm.SignInAsync(user, false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginVm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm m, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(m);

        var sonuc = await _sm.PasswordSignInAsync(m.Email, m.Sifre, m.BeniHatirla, lockoutOnFailure: false);
        if (sonuc.Succeeded)
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl) : RedirectToAction("Index", "Home");

        ModelState.AddModelError("", "E-posta veya şifre hatalı.");
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _sm.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var user = await _um.GetUserAsync(User);
        return View(user);
    }

    // MCP istemcisi için yeni erişim anahtarı üretir; anahtar yalnızca bir kez gösterilir
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TokenUret()
    {
        var user = await _um.GetUserAsync(User);
        if (user == null) return NotFound();

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        user.McpTokenHash = McpTokenHandler.Ozet(token);
        await _um.UpdateAsync(user);

        TempData["Token"] = token;
        return RedirectToAction(nameof(Profil));
    }
}
