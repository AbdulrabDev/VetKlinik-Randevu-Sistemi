using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using VetKlinik.Mcp;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQLite). Bağlantı dizesi appsettings.json içinde, parola içermez.
builder.Services.AddDbContext<ApplicationDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// ASP.NET Core Identity (ödevdeki admin şifresi "sau" olduğu için kurallar gevşetildi)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 3;
    o.Password.RequireDigit = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// API adreslerinde giriş sayfasına yönlendirmek yerine 401/403 döndür
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 401;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 403;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP ucu için Bearer token ile kimlik doğrulama
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenHandler>(McpTokenHandler.SemaAdi, _ => { });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolicy", p => p.AddAuthenticationSchemes(McpTokenHandler.SemaAdi).RequireAuthenticatedUser());

// İş kuralları servis katmanında (MVC + API + MCP ortak kullanır)
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews(o =>
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// MCP sunucusu (resmi C# SDK)
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<VetTools>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseRequestLocalization("en-US");   // ondalık ayracı nokta: istemci doğrulamasıyla uyumlu
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapMcp("/mcp").RequireAuthorization("McpPolicy");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
