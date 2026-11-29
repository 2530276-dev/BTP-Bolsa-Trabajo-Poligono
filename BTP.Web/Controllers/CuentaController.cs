using System.Security.Claims;
using System.Text;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace BTP.Web.Controllers
{
    // Registro, inicio de sesión (correo o Google), recuperación de contraseña y cierre de sesión
    public class CuentaController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IServicioCorreo _correo;
        private readonly ILogger<CuentaController> _logger;

        public CuentaController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IServicioCorreo correo,
            ILogger<CuentaController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _correo = correo;
            _logger = logger;
        }

        // ===================== Registro con correo =====================

        // GET: /Cuenta/Registro
        [HttpGet]
        public IActionResult Registro(TipoCuenta tipo = TipoCuenta.Candidato)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegistroViewModel { TipoCuenta = tipo });
        }

        // POST: /Cuenta/Registro
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(RegistroViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var usuario = new ApplicationUser
            {
                UserName = modelo.Email,
                Email = modelo.Email,
                NombreCompleto = modelo.NombreCompleto.Trim()
            };

            var resultado = await _userManager.CreateAsync(usuario, modelo.Password);

            if (!resultado.Succeeded)
            {
                AgregarErrores(resultado);
                return View(modelo);
            }

            return await TerminarRegistroAsync(usuario, modelo.TipoCuenta);
        }

        // ===================== Inicio de sesión con correo =====================

        // GET: /Cuenta/IniciarSesion
        [HttpGet]
        public IActionResult IniciarSesion(string? returnUrl = null)
        {
            return View(new IniciarSesionViewModel { ReturnUrl = returnUrl });
        }

        // POST: /Cuenta/IniciarSesion
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IniciarSesion(IniciarSesionViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _signInManager.PasswordSignInAsync(
                modelo.Email, modelo.Password, modelo.Recordarme, lockoutOnFailure: true);

            var usuarioIntento = await _userManager.FindByEmailAsync(modelo.Email);

            // BTP-RN-19 / BTP-RNN-08: cuenta suspendida por el Centro (con su motivo general)
            // BTP-RNN-01: bloqueo temporal tras 3 intentos (con el tiempo que falta)
            if (resultado.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, MensajeDeAcceso(usuarioIntento)
                    ?? Seguridad.MensajeBloqueo(null, DateTimeOffset.Now));
                return View(modelo);
            }

            if (!resultado.Succeeded)
            {
                var fallidos = usuarioIntento == null ? 0 : await _userManager.GetAccessFailedCountAsync(usuarioIntento);

                ModelState.AddModelError(string.Empty, fallidos > 0
                    ? Seguridad.MensajeIntentosRestantes(fallidos) + " Si te registraste con Google, usa «Continuar con Google»."
                    : "Correo o contraseña incorrectos. Si te registraste con Google, usa el botón «Continuar con Google».");
                return View(modelo);
            }

            var usuario = await _userManager.FindByEmailAsync(modelo.Email);
            return await RedirigirDespuesDeEntrarAsync(usuario, modelo.ReturnUrl);
        }

        // ===================== Inicio de sesión con Google =====================

        // POST: /Cuenta/LoginExterno  (manda al usuario a la página de Google)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LoginExterno(string proveedor, string? returnUrl = null, TipoCuenta? tipo = null)
        {
            var urlRegreso = Url.Action(nameof(CallbackExterno), "Cuenta", new { returnUrl, tipo });
            var propiedades = _signInManager.ConfigureExternalAuthenticationProperties(proveedor, urlRegreso);

            // Google siempre muestra el selector de cuentas ("Elige una cuenta" / "Usar otra cuenta"),
            // aunque el navegador ya tenga una sesión de Google abierta
            propiedades.SetParameter("prompt", "select_account");

            return Challenge(propiedades, proveedor);
        }

        // GET: /Cuenta/CallbackExterno  (Google regresa aquí)
        [HttpGet]
        public async Task<IActionResult> CallbackExterno(string? returnUrl = null, TipoCuenta? tipo = null, string? remoteError = null)
        {
            if (remoteError != null)
            {
                TempData["Error"] = "No se pudo iniciar sesión con Google. Intenta de nuevo.";
                _logger.LogWarning("Error del proveedor externo: {Error}", remoteError);
                return RedirectToAction(nameof(IniciarSesion));
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                TempData["Error"] = "No recibimos los datos de Google. Intenta de nuevo.";
                return RedirectToAction(nameof(IniciarSesion));
            }

            // 1. Si la cuenta de Google ya está vinculada, entra directo
            var resultado = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

            if (resultado.Succeeded)
            {
                var vinculado = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
                return await RedirigirDespuesDeEntrarAsync(vinculado, returnUrl);
            }

            if (resultado.IsLockedOut)
            {
                var bloqueado = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
                TempData["Error"] = MensajeDeAcceso(bloqueado) ?? Seguridad.MensajeBloqueo(null, DateTimeOffset.Now);
                return RedirectToAction(nameof(IniciarSesion));
            }

            var correo = info.Principal.FindFirstValue(ClaimTypes.Email);

            if (string.IsNullOrEmpty(correo))
            {
                TempData["Error"] = "Tu cuenta de Google no compartió el correo. Regístrate con correo y contraseña.";
                return RedirectToAction(nameof(Registro));
            }

            // 2. Si ya existe una cuenta con ese correo, se vincula con Google
            var existente = await _userManager.FindByEmailAsync(correo);

            if (existente != null)
            {
                if (await _userManager.IsLockedOutAsync(existente))
                {
                    TempData["Error"] = MensajeDeAcceso(existente) ?? Seguridad.MensajeBloqueo(null, DateTimeOffset.Now);
                    return RedirectToAction(nameof(IniciarSesion));
                }

                var vincular = await _userManager.AddLoginAsync(existente, info);

                if (!vincular.Succeeded)
                {
                    TempData["Error"] = "No se pudo vincular tu cuenta de Google.";
                    return RedirectToAction(nameof(IniciarSesion));
                }

                await _signInManager.SignInAsync(existente, isPersistent: false);
                await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
                TempData["Exito"] = "Vinculamos tu cuenta de Google. Desde ahora puedes entrar con ella.";
                return await RedirigirDespuesDeEntrarAsync(existente, returnUrl);
            }

            // 3. Usuario nuevo: pide nombre y tipo de cuenta
            return View("CompletarRegistro", new CompletarRegistroViewModel
            {
                Email = correo,
                NombreCompleto = info.Principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                TipoCuenta = tipo ?? TipoCuenta.Candidato,
                Proveedor = info.ProviderDisplayName ?? info.LoginProvider,
                ReturnUrl = returnUrl
            });
        }

        // POST: /Cuenta/CompletarRegistro  (crea la cuenta del usuario nuevo de Google)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompletarRegistro(CompletarRegistroViewModel modelo)
        {
            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                TempData["Error"] = "La sesión con Google expiró. Intenta de nuevo.";
                return RedirectToAction(nameof(IniciarSesion));
            }

            // El correo siempre se toma de Google, no del formulario
            var correo = info.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            modelo.Email = correo;
            modelo.Proveedor = info.ProviderDisplayName ?? info.LoginProvider;

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var usuario = new ApplicationUser
            {
                UserName = correo,
                Email = correo,
                EmailConfirmed = true,
                NombreCompleto = modelo.NombreCompleto.Trim()
            };

            var resultado = await _userManager.CreateAsync(usuario);

            if (resultado.Succeeded)
            {
                resultado = await _userManager.AddLoginAsync(usuario, info);
            }

            if (!resultado.Succeeded)
            {
                AgregarErrores(resultado);
                return View(modelo);
            }

            return await TerminarRegistroAsync(usuario, modelo.TipoCuenta);
        }

        // ===================== Recuperar contraseña por correo =====================

        // GET: /Cuenta/OlvideContrasena
        [HttpGet]
        public IActionResult OlvideContrasena()
        {
            return View(new OlvideContrasenaViewModel());
        }

        // POST: /Cuenta/OlvideContrasena
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var usuario = await _userManager.FindByEmailAsync(modelo.Email);

            // Por seguridad no se dice si el correo existe o no
            if (usuario != null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
                var codigo = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                var enlace = Url.Action(
                    nameof(RestablecerContrasena),
                    "Cuenta",
                    new { correo = usuario.Email, codigo },
                    Request.Scheme)!;

                await _correo.EnviarAsync(
                    usuario.Email!,
                    "Restablece tu contraseña de BTP",
                    PlantillasCorreo.RestablecerContrasena(usuario.NombreCompleto, enlace));
            }

            return View("OlvideContrasenaEnviado", modelo.Email);
        }

        // GET: /Cuenta/RestablecerContrasena?correo=...&codigo=...
        [HttpGet]
        public IActionResult RestablecerContrasena(string? correo, string? codigo)
        {
            if (string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(codigo))
            {
                TempData["Error"] = "El enlace no es válido.";
                return RedirectToAction(nameof(OlvideContrasena));
            }

            return View(new RestablecerContrasenaViewModel { Email = correo, Codigo = codigo });
        }

        // POST: /Cuenta/RestablecerContrasena
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestablecerContrasena(RestablecerContrasenaViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var usuario = await _userManager.FindByEmailAsync(modelo.Email);

            if (usuario == null)
            {
                TempData["Exito"] = "Contraseña actualizada. Ya puedes iniciar sesión.";
                return RedirectToAction(nameof(IniciarSesion));
            }

            string token;

            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(modelo.Codigo));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "El enlace no es válido. Solicita uno nuevo.");
                return View(modelo);
            }

            var resultado = await _userManager.ResetPasswordAsync(usuario, token, modelo.Password);

            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    var mensaje = error.Code == "InvalidToken"
                        ? "El enlace venció o ya se usó. Solicita uno nuevo."
                        : error.Description;
                    ModelState.AddModelError(string.Empty, mensaje);
                }

                return View(modelo);
            }

            TempData["Exito"] = "Contraseña actualizada. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(IniciarSesion));
        }

        // ===================== Cerrar sesión =====================

        // POST: /Cuenta/CerrarSesion
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CerrarSesion()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // GET: /Cuenta/SesionExpirada
        // BTP-RNN-07: el script de inactividad llega aquí a los 15 minutos sin actividad
        [HttpGet]
        public async Task<IActionResult> SesionExpirada()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                await _signInManager.SignOutAsync();
            }

            TempData["Aviso"] = "Tu sesión se cerró por inactividad. Vuelve a iniciar sesión para continuar.";
            return RedirectToAction(nameof(IniciarSesion));
        }

        // GET: /Cuenta/MantenerSesion
        // BTP-RNN-07: cuando la persona sigue trabajando en la página (escribe, hace clic), renueva la sesión
        [HttpGet]
        [Authorize]
        public IActionResult MantenerSesion()
        {
            return NoContent();
        }

        private static string? MensajeDeAcceso(ApplicationUser? usuario)
        {
            return usuario == null
                ? null
                : Seguridad.MensajeAcceso(new ApplicationUserEstado(usuario.MotivoSuspension, usuario.LockoutEnd), DateTimeOffset.Now);
        }

        // GET: /Cuenta/AccesoDenegado
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        // ===================== Métodos de apoyo =====================

        // Asigna el rol, inicia sesión, envía el correo de bienvenida y manda a completar el perfil
        private async Task<IActionResult> TerminarRegistroAsync(ApplicationUser usuario, TipoCuenta tipo)
        {
            var esEmpresa = tipo == TipoCuenta.Empresa;
            var rol = esEmpresa ? Roles.Empresa : Roles.Candidato;

            await _userManager.AddToRoleAsync(usuario, rol);
            await _signInManager.SignInAsync(usuario, isPersistent: false);

            // Borra la cookie temporal de Google (si se registró con Google)
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            var urlPerfil = esEmpresa
                ? Url.Action("Perfil", "Empresas", null, Request.Scheme)!
                : Url.Action("Perfil", "Candidatos", null, Request.Scheme)!;

            await _correo.EnviarAsync(
                usuario.Email!,
                "Bienvenido a la Bolsa de Trabajo Polígono",
                PlantillasCorreo.Bienvenida(usuario.NombreCompleto, esEmpresa, urlPerfil));

            TempData["Exito"] = "¡Cuenta creada! Te enviamos un correo de bienvenida. Completa tu perfil para continuar.";

            return esEmpresa
                ? RedirectToAction("Perfil", "Empresas")
                : RedirectToAction("Perfil", "Candidatos");
        }

        private async Task<IActionResult> RedirigirDespuesDeEntrarAsync(ApplicationUser? usuario, string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (usuario != null && await _userManager.IsInRoleAsync(usuario, Roles.Administrador))
            {
                return RedirectToAction("Index", "Panel", new { area = "Admin" });
            }

            if (usuario != null && await _userManager.IsInRoleAsync(usuario, Roles.Empresa))
            {
                return RedirectToAction("MisVacantes", "Vacantes");
            }

            return RedirectToAction("Index", "Vacantes");
        }

        private void AgregarErrores(IdentityResult resultado)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
