using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BTP.Web.Areas.Admin.Controllers
{
    // Admin > Integración con COP.
    // El Centro solo ve el estado técnico del envío (conteos y errores). Nunca ve datos de las entrevistas:
    // son un asunto entre la empresa y el candidato.
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class IntegracionCopController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OpcionesCop _opciones;

        public IntegracionCopController(ApplicationDbContext context, IOptions<OpcionesCop> opciones)
        {
            _context = context;
            _opciones = opciones.Value;
        }

        // GET: /Admin/IntegracionCop
        public async Task<IActionResult> Index()
        {
            var ahoraUtc = DateTime.UtcNow;
            var envios = _context.EnviosCopPendientes.AsNoTracking();

            var ultimoConError = await envios
                .Where(e => e.UltimoError != null && e.UltimoIntentoUtc != null)
                .OrderByDescending(e => e.UltimoIntentoUtc)
                .Select(e => new { e.UltimoError, e.UltimoIntentoUtc })
                .FirstOrDefaultAsync();

            var modelo = new IntegracionCopViewModel
            {
                Configurada = _opciones.EstaConfigurada,
                ClaveConfigurada = !string.IsNullOrWhiteSpace(_opciones.ClaveIntegracion),
                ClaveRetornoConfigurada = !string.IsNullOrWhiteSpace(_opciones.ClaveRetorno),
                ConfirmacionesDesdeCop = await _context.Entrevistas.CountAsync(e => e.ConfirmadaDesdeCop),
                UrlBase = _opciones.UrlBase,
                UrlPublicaBtp = _opciones.UrlPublicaBtp,
                Pendientes = await envios.CountAsync(e => !e.Abandonado),
                ListosParaEnviar = await envios.CountAsync(e => !e.Abandonado && e.ProximoIntentoUtc <= ahoraUtc),
                ConReintentos = await envios.CountAsync(e => !e.Abandonado && e.Intentos > 0),
                Abandonados = await envios.CountAsync(e => e.Abandonado),
                UltimoError = ultimoConError?.UltimoError,
                FechaUltimoError = ultimoConError?.UltimoIntentoUtc == null
                    ? null
                    : HoraMexico.DesdeUtc(ultimoConError.UltimoIntentoUtc.Value),
                CandidatosQueComparten = await _context.Candidatos.CountAsync(c => c.MostrarEntrevistasEnCop)
            };

            return View(modelo);
        }

        // POST: /Admin/IntegracionCop/ReintentarAhora
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReintentarAhora()
        {
            var total = await ProcesadorEnviosCop.ReprogramarTodosAsync(_context);

            TempData["Exito"] = total == 0
                ? "No hay envíos pendientes."
                : $"Se reintentarán {total} envío(s) en unos segundos. Recarga la página para ver el resultado.";

            return RedirectToAction(nameof(Index));
        }
    }
}
