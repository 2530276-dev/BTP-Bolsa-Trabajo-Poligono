using BTP.Web.Data;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // Avisos de la campanita: lista, abrir un aviso y marcar todos como leídos
    [Authorize]
    public class NotificacionesController : Controller
    {
        // Cuántos avisos se muestran en la página completa
        private const int MaximoEnPagina = 50;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificacionesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Notificaciones
        public async Task<IActionResult> Index()
        {
            var usuarioId = _userManager.GetUserId(User)!;

            var modelo = new CampanitaViewModel
            {
                NoLeidas = await Notificador.ContarNoLeidasAsync(_context, usuarioId),
                Recientes = await Notificador.RecientesAsync(_context, usuarioId, MaximoEnPagina)
            };

            return View(modelo);
        }

        // GET: /Notificaciones/Lista
        // La campanita la consulta cada 30 segundos; regresa solo la lista
        // y el número de avisos sin leer en el encabezado X-Notificaciones-NoLeidas.
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Lista()
        {
            var usuarioId = _userManager.GetUserId(User)!;

            var modelo = new CampanitaViewModel
            {
                NoLeidas = await Notificador.ContarNoLeidasAsync(_context, usuarioId),
                Recientes = await Notificador.RecientesAsync(_context, usuarioId)
            };

            Response.Headers["X-Notificaciones-NoLeidas"] = modelo.NoLeidas.ToString();
            return PartialView("_ListaNotificaciones", modelo);
        }

        // POST: /Notificaciones/Abrir/5
        // Marca el aviso como leído y lleva a la página relacionada
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Abrir(int id)
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var notificacion = await _context.Notificaciones
                .FirstOrDefaultAsync(n => n.Id == id && n.UsuarioId == usuarioId);

            if (notificacion == null)
            {
                return NotFound();
            }

            if (!notificacion.Leida)
            {
                notificacion.Leida = true;
                await _context.SaveChangesAsync();
            }

            if (Notificador.EsUrlLocal(notificacion.Url))
            {
                return LocalRedirect(notificacion.Url!);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Notificaciones/MarcarTodas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarTodas()
        {
            var usuarioId = _userManager.GetUserId(User)!;
            var pendientes = await _context.Notificaciones
                .Where(n => n.UsuarioId == usuarioId && !n.Leida)
                .ToListAsync();

            foreach (var notificacion in pendientes)
            {
                notificacion.Leida = true;
            }

            await _context.SaveChangesAsync();

            // Regresa a la página donde estaba la persona
            var origen = Request?.Headers.Referer.ToString();

            if (Uri.TryCreate(origen, UriKind.Absolute, out var direccion)
                && Request != null
                && string.Equals(direccion.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase)
                && Notificador.EsUrlLocal(direccion.PathAndQuery))
            {
                return LocalRedirect(direccion.PathAndQuery);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
