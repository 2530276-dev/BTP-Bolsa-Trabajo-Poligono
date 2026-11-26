using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BTP.Web.Areas.Admin.Controllers
{
    // Consulta de usuarios y bloqueo/desbloqueo de cuentas
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class UsuariosController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UsuariosController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // GET: /Admin/Usuarios?rol=Empresa
        public async Task<IActionResult> Index(string? rol)
        {
            var usuarios = _userManager.Users
                .OrderByDescending(u => u.FechaRegistro)
                .ToList();

            var listado = new List<UsuarioListadoViewModel>();

            foreach (var usuario in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(usuario);
                var rolUsuario = roles.FirstOrDefault() ?? "Sin rol";

                if (!string.IsNullOrEmpty(rol) && rolUsuario != rol)
                {
                    continue;
                }

                listado.Add(new UsuarioListadoViewModel
                {
                    Id = usuario.Id,
                    NombreCompleto = usuario.NombreCompleto,
                    Email = usuario.Email ?? string.Empty,
                    Rol = rolUsuario,
                    FechaRegistro = usuario.FechaRegistro,
                    Bloqueado = usuario.LockoutEnd.HasValue && usuario.LockoutEnd > DateTimeOffset.Now
                });
            }

            ViewBag.Rol = rol;
            return View(listado);
        }

        // POST: /Admin/Usuarios/CambiarBloqueo/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarBloqueo(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            if (usuario.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "No puedes bloquear tu propia cuenta.";
                return RedirectToAction(nameof(Index));
            }

            var bloqueado = usuario.LockoutEnd.HasValue && usuario.LockoutEnd > DateTimeOffset.Now;

            await _userManager.SetLockoutEnabledAsync(usuario, true);
            await _userManager.SetLockoutEndDateAsync(usuario, bloqueado ? null : DateTimeOffset.MaxValue);

            TempData["Exito"] = bloqueado
                ? $"Se desbloqueó la cuenta de {usuario.NombreCompleto}."
                : $"Se bloqueó la cuenta de {usuario.NombreCompleto}.";

            return RedirectToAction(nameof(Index));
        }
    }
}
