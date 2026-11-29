using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Areas.Admin.Controllers
{
    // BTP-RN-19, BTP-RN-20 y BTP-RNN-08: consulta de usuarios, suspensión con motivo y retiro de perfiles
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class UsuariosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsuariosController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin/Usuarios?rol=Empresa
        public async Task<IActionResult> Index(string? rol)
        {
            var usuarios = _userManager.Users
                .OrderByDescending(u => u.FechaRegistro)
                .ToList();

            var perfiles = await _context.Candidatos
                .AsNoTracking()
                .ToDictionaryAsync(c => c.UsuarioId, c => c);

            var ahora = DateTimeOffset.Now;
            var listado = new List<UsuarioListadoViewModel>();

            foreach (var usuario in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(usuario);
                var rolUsuario = roles.FirstOrDefault() ?? "Sin rol";

                if (!string.IsNullOrEmpty(rol) && rolUsuario != rol)
                {
                    continue;
                }

                var suspendido = usuario.MotivoSuspension != null;
                perfiles.TryGetValue(usuario.Id, out var perfil);

                listado.Add(new UsuarioListadoViewModel
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto,
                    Email = usuario.Email ?? string.Empty,
                    Rol = rolUsuario,
                    FechaRegistro = usuario.FechaRegistro,
                    Suspendido = suspendido,
                    MotivoSuspension = usuario.MotivoSuspension,
                    BloqueoTemporal = !suspendido && usuario.LockoutEnd.HasValue && usuario.LockoutEnd > ahora,
                    CandidatoId = perfil?.Id,
                    PerfilRetirado = perfil?.PerfilRetirado ?? false,
                    MotivoRetiro = perfil?.MotivoRetiro
                });
            }

            ViewBag.Rol = rol;
            return View(listado);
        }

        // GET: /Admin/Usuarios/Suspender/id
        public async Task<IActionResult> Suspender(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            return View(new ModeracionViewModel
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Email = usuario.Email ?? string.Empty
            });
        }

        // POST: /Admin/Usuarios/Suspender
        // BTP-RN-19: la cuenta no puede entrar y la persona ve el motivo general
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Suspender(ModeracionViewModel modelo)
        {
            var usuario = await _userManager.FindByIdAsync(modelo.Id);

            if (usuario == null)
            {
                return NotFound();
            }

            if (usuario.Id == _userManager.GetUserId(User) || await _userManager.IsInRoleAsync(usuario, Roles.Administrador))
            {
                TempData["Error"] = "No se puede suspender una cuenta de administración.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(modelo.Motivo))
            {
                ModelState.AddModelError(nameof(modelo.Motivo), "Escribe el motivo. La persona verá este texto.");
            }

            if (!ModelState.IsValid)
            {
                modelo.NombreCompleto = usuario.NombreCompleto;
                modelo.Email = usuario.Email ?? string.Empty;
                return View(modelo);
            }

            usuario.MotivoSuspension = modelo.Motivo.Trim();
            await _userManager.UpdateAsync(usuario);
            await _userManager.SetLockoutEnabledAsync(usuario, true);
            await _userManager.SetLockoutEndDateAsync(usuario, DateTimeOffset.MaxValue);

            // Cierra la sesión que tenga abierta (se revisa cada minuto)
            await _userManager.UpdateSecurityStampAsync(usuario);

            TempData["Exito"] = $"Se suspendió la cuenta de {usuario.NombreCompleto}.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Usuarios/Reactivar/id
        // También quita un bloqueo temporal por intentos fallidos
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivar(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            usuario.MotivoSuspension = null;
            await _userManager.UpdateAsync(usuario);
            await _userManager.SetLockoutEndDateAsync(usuario, null);
            await _userManager.ResetAccessFailedCountAsync(usuario);

            TempData["Exito"] = $"La cuenta de {usuario.NombreCompleto} está activa otra vez.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Usuarios/RetirarPerfil/id
        public async Task<IActionResult> RetirarPerfil(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            var perfil = await _context.Candidatos.AnyAsync(c => c.UsuarioId == id);

            if (usuario == null || !perfil)
            {
                return NotFound();
            }

            return View(new ModeracionViewModel
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Email = usuario.Email ?? string.Empty
            });
        }

        // POST: /Admin/Usuarios/RetirarPerfil
        // BTP-RN-20: oculta el perfil del buscador de negocios y guarda el motivo (la cuenta sigue activa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RetirarPerfil(ModeracionViewModel modelo)
        {
            var perfil = await _context.Candidatos
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(c => c.UsuarioId == modelo.Id);

            if (perfil == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(modelo.Motivo))
            {
                ModelState.AddModelError(nameof(modelo.Motivo), "Escribe el motivo. La persona verá este texto.");
            }

            if (!ModelState.IsValid)
            {
                modelo.NombreCompleto = perfil.NombreCompleto;
                modelo.Email = perfil.Usuario?.Email ?? string.Empty;
                return View(modelo);
            }

            perfil.PerfilRetirado = true;
            perfil.MotivoRetiro = modelo.Motivo.Trim();
            await _context.SaveChangesAsync();

            TempData["Exito"] = $"El perfil de {perfil.NombreCompleto} se retiró del buscador de negocios.";
            return RedirectToAction(nameof(Index), new { rol = Roles.Candidato });
        }

        // POST: /Admin/Usuarios/RestaurarPerfil/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestaurarPerfil(string id)
        {
            var perfil = await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == id);

            if (perfil == null)
            {
                return NotFound();
            }

            perfil.PerfilRetirado = false;
            perfil.MotivoRetiro = null;
            await _context.SaveChangesAsync();

            TempData["Exito"] = $"El perfil de {perfil.NombreCompleto} se restauró.";
            return RedirectToAction(nameof(Index), new { rol = Roles.Candidato });
        }
    }
}
