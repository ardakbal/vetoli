using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vetoli.Data;
using Vetoli.Models.Entities;
using Vetoli.Security;
using Vetoli.Services;

// 1. EVRE: Kurucu
var builder = WebApplication.CreateBuilder(args);

// 2. EVRE: Servis Kayıtları (DI Container)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity ("sau" şifresine izin veren politika)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Kimlik Cookie güvenliği ve yönlendirme yolları (Hafta 7 + Faz 9 REST API 401/403 durum kodları)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "Vetoli.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Oturum (Session) servisi kaydı - Aktif evcil hayvan seçimi vb. durumlar için (Hafta 7)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.Name = "Vetoli.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.IsEssential = true;
});

// Ortak iş mantığı servisleri (Hafta 2 — AddScoped DI kaydı)
builder.Services.AddScoped<IHesapServisi, HesapServisi>();
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<IHizmetServisi, HizmetServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IPanelServisi, PanelServisi>();
builder.Services.AddScoped<IRaporServisi, RaporServisi>();

// MCP (Model Context Protocol) Kişisel Bearer Kimlik Doğrulama ve Sunucu Kaydı (Faz 10 — Ödev §6)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMcpTokenServisi, McpTokenServisi>();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpSabitleri.KimlikSemasi,
        _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpSabitleri.YetkiPolitikasi, politika =>
    {
        politika.AddAuthenticationSchemes(McpSabitleri.KimlikSemasi);
        politika.RequireAuthenticatedUser();
    });

builder.Services
    .AddMcpServer(secenekler =>
    {
        secenekler.ServerInfo = new()
        {
            Name = "Vetoli-MCP-Sunucusu",
            Version = "1.0.0"
        };
        secenekler.ServerInstructions =
            "Vetoli Çoklu Veteriner Kliniği Randevu ve Hasta Takip Sistemi MCP Sunucusu. " +
            "Oturum sahibinin hayvan aşı geçmişi ve yaklaşan aşıları için 'asi_takvimi', " +
            "belirli tarih ve hizmet süresine göre uygun hekim ve boş saatler için 'uygun_saatler', " +
            "'Bekliyor' durumunda süre çakışma kontrollü yeni randevu oluşturmak için 'randevu_olustur' " +
            "ve kayıtlı hayvan/hizmet/hekim kimliklerini öğrenmek için 'klinik_rehberi_ve_hayvanlarim' araçlarını kullanınız.";
    })
    .WithHttpTransport()
    .WithToolsFromAssembly();

// MVC, global CSRF koruması (Hafta 5 Detay) ve Türkçe Model Binding mesajları (Hafta 6 Detay)
builder.Services.AddControllersWithViews(secenekler =>
{
    secenekler.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    var m = secenekler.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}', {alan} için geçerli bir değer değil.");
    m.SetMissingBindRequiredValueAccessor(alan => $"'{alan}' alanı zorunludur.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçersiz.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanı sayısal bir değer olmalıdır.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Girilen değer bir sayı olmalıdır.");
});

// 3. EVRE: Uygulama İnşası ve Otomatik Seed Data
var app = builder.Build();

await DbInitializer.SeedAsync(app);

// 4. EVRE: Middleware Pipeline (Sıra Kritik - Hafta 2, 6, 7)
// Kültür sabitlemesi (tr-TR) mutlaka UseRouting ve Model Binding'den önce çalışmalı
var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = [trKultur],
    SupportedUICultures = [trKultur]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Çalışma zamanında yüklenen dosyalar (hayvan/profil fotoğrafları) için (Hafta 1 Detay §9)
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseSession();

app.MapStaticAssets();

// Resmî MCP Sunucusu Ucu — Yalnızca Kişisel Bearer Token ile Yetkilendirilmiş İstekleri Kabul Eder (Ödev §6.4)
app.MapMcp("/mcp").RequireAuthorization(McpSabitleri.YetkiPolitikasi);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
