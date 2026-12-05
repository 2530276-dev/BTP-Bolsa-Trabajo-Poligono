using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

// PostgreSQL guarda las fechas tal como las manda la app (hora de México), igual que lo hacía SQL Server.
// Debe ir antes de usar la base de datos.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Base de datos PostgreSQL (Neon). La cadena va en user-secrets o en la variable de entorno del servidor.
// Acepta el formato "Host=...;Database=..." o la dirección postgresql://usuario:clave@servidor/base que da Neon.
var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(cadenaConexion))
{
    throw new InvalidOperationException(
        "Falta la cadena de conexión 'ConnectionStrings:DefaultConnection'. Revisa DESPLIEGUE.md.");
}

builder.Services.AddDbContext<ApplicationDbContext>(opciones =>
    opciones.UseNpgsql(CadenaConexion.Normalizar(cadenaConexion), postgres =>
        postgres.EnableRetryOnFailure(3)));

// Identity con roles (Administrador, Empresa, Candidato)
builder.Services
    // Contraseñas y bloqueo (BTP-RNN-01: 3 intentos, 10 minutos). Ver Helpers/Seguridad.cs
    .AddIdentity<ApplicationUser, IdentityRole>(Seguridad.ConfigurarIdentity)
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<IdentityErroresEspanol>()
    .AddDefaultTokenProviders();

// Llaves de cifrado de cookies y enlaces: así las sesiones y los enlaces de "olvidé mi contraseña"
// siguen funcionando después de reiniciar el servidor.
// En Render el disco se borra al reiniciar, por eso con "Archivos:Almacen" = "BaseDatos" se guardan en la base.
var proteccion = builder.Services
    .AddDataProtection()
    .SetApplicationName("BTP");

if (AlmacenArchivos.UsaBaseDatos(builder.Configuration))
{
    proteccion.PersistKeysToDbContext<ApplicationDbContext>();
}
else
{
    var carpetaPrivada = RutasPrivadas.Carpeta(builder.Configuration, builder.Environment.ContentRootPath);
    proteccion.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(carpetaPrivada, "llaves")));
}

// Si el servidor está detrás de un proxy (Azure, Nginx, etc.), respeta el https original
builder.Services.Configure<ForwardedHeadersOptions>(opciones =>
    opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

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
            // (en el servidor: https://TU-DOMINIO/signin-google)
            opciones.CallbackPath = "/signin-google";
        });
}

// Servicio de correo. Configuración en la sección "Correo".
// "Proveedor" = "Brevo" usa la API de Brevo por HTTPS (funciona en Render gratis);
// "Smtp" usa un servidor SMTP como Gmail.
builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection("Correo"));

var opcionesCorreo = builder.Configuration.GetSection("Correo").Get<OpcionesCorreo>() ?? new OpcionesCorreo();

if (opcionesCorreo.UsaBrevo)
{
    builder.Services.AddHttpClient<IServicioCorreo, ServicioCorreoBrevo>();
}
else
{
    builder.Services.AddScoped<IServicioCorreo, ServicioCorreoSmtp>();
}

// Integración con COP (app móvil de citas del Centro): las entrevistas de los candidatos que dieron permiso
// se mandan a COP en segundo plano. La clave va en user-secrets o en la variable Cop__ClaveIntegracion.
// Ver README, sección "Integración con COP".
builder.Services.Configure<OpcionesCop>(builder.Configuration.GetSection("Cop"));
builder.Services.AddHttpClient<ClienteCop>();
builder.Services.AddScoped<ProcesadorEnviosCop>();
builder.Services.AddHostedService<ServicioEnviosCop>();

// Reporte mensual del administrador
builder.Services.AddScoped<ServicioReportes>();

// BTP-RI-05: exportaciones en Excel y PDF
builder.Services.AddScoped<ServicioExportaciones>();

// BTP-RNN-07: la sesión se cierra tras 15 minutos sin actividad.
// "Mantener sesión iniciada" conserva la cookie al cerrar el navegador, pero tampoco pasa de 15 minutos sin actividad.
builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Cuenta/IniciarSesion";
    opciones.LogoutPath = "/Cuenta/CerrarSesion";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    opciones.ExpireTimeSpan = TimeSpan.FromMinutes(Seguridad.MinutosInactividad);
    opciones.SlidingExpiration = true;

    // Renueva la cookie en cada visita (por defecto solo lo hace a la mitad del tiempo),
    // así los 15 minutos se cuentan desde la última actividad real.
    var validarSello = opciones.Events.OnValidatePrincipal;
    opciones.Events.OnValidatePrincipal = async contexto =>
    {
        await validarSello(contexto);

        if (contexto.Principal != null)
        {
            contexto.ShouldRenew = true;
        }
    };
});

// BTP-RN-19: si el Centro suspende una cuenta, su sesión abierta se cierra en menos de un minuto
builder.Services.Configure<SecurityStampValidatorOptions>(opciones =>
    opciones.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.AddControllersWithViews(opciones =>
{
    // Mensajes en español cuando un dato no se puede convertir (por ejemplo una fecha 31/02/2026)
    var mensajes = opciones.ModelBindingMessageProvider;
    mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"«{valor}» no es válido para {campo}. Revisa el formato.");
    mensajes.SetValueIsInvalidAccessor(valor => $"«{valor}» no es un valor válido.");
    mensajes.SetValueMustBeANumberAccessor(campo => $"{campo} debe ser un número.");
    mensajes.SetValueMustNotBeNullAccessor(campo => $"{campo} es obligatorio.");
    mensajes.SetMissingBindRequiredValueAccessor(campo => $"Falta el valor de {campo}.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"«{valor}» no es válido.");
    mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor de {campo} no es válido.");
    mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor no es válido.");
    mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "El campo debe ser un número.");
});

// Escribe acentos y ñ tal cual en el HTML (sin convertirlos a &#xE1;)
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(opciones =>
    opciones.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

app.UseForwardedHeaders();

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

// Migraciones, roles, administrador, categorías y (solo en desarrollo) datos de demostración
await SeedData.InicializarAsync(app.Services);

app.Run();
