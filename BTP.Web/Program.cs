using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Base de datos SQL Server (cadena en appsettings.json)
var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContext<ApplicationDbContext>(opciones =>
    opciones.UseSqlServer(cadenaConexion));

// Identity con roles (Administrador, Empresa, Candidato)
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(opciones =>
    {
        opciones.User.RequireUniqueEmail = true;
        opciones.SignIn.RequireConfirmedAccount = false;

        opciones.Password.RequiredLength = 8;
        opciones.Password.RequireDigit = true;
        opciones.Password.RequireLowercase = true;
        opciones.Password.RequireUppercase = true;
        opciones.Password.RequireNonAlphanumeric = false;

        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<IdentityErroresEspanol>()
    .AddDefaultTokenProviders();

// Los enlaces para restablecer contraseña vencen en 3 horas
builder.Services.Configure<DataProtectionTokenProviderOptions>(opciones =>
    opciones.TokenLifespan = TimeSpan.FromHours(3));

// Inicio de sesión con Google (solo se activa si hay ClientId y ClientSecret configurados)
var googleClientId = builder.Configuration["Autenticacion:Google:ClientId"];
var googleClientSecret = builder.Configuration["Autenticacion:Google:ClientSecret"];

if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services
        .AddAuthentication()
        .AddGoogle(opciones =>
        {
            opciones.ClientId = googleClientId;
            opciones.ClientSecret = googleClientSecret;
            // URL que se registra en Google Cloud: http://localhost:5231/signin-google
            opciones.CallbackPath = "/signin-google";
        });
}

// Servicio de correo (SMTP). Configuración en la sección "Correo"
builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection("Correo"));
builder.Services.AddScoped<IServicioCorreo, ServicioCorreoSmtp>();

builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Cuenta/IniciarSesion";
    opciones.LogoutPath = "/Cuenta/CerrarSesion";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
    opciones.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();

// Escribe acentos y ñ tal cual en el HTML (sin convertirlos a &#xE1;)
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(opciones =>
    opciones.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// Formato mexicano para fechas y moneda ($8,000.00)
var culturaMx = new CultureInfo("es-MX");
CultureInfo.DefaultThreadCurrentCulture = culturaMx;
CultureInfo.DefaultThreadCurrentUICulture = culturaMx;

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culturaMx),
    SupportedCultures = new[] { culturaMx },
    SupportedUICultures = new[] { culturaMx }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Ruta del área de administración: /Admin/Panel
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Migraciones, roles, administrador, categorías y datos de demostración
await SeedData.InicializarAsync(app.Services);

app.Run();
