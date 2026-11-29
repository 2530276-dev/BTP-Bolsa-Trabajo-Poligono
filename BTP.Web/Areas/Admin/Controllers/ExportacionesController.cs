using BTP.Web.Helpers;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTP.Web.Areas.Admin.Controllers
{
    // BTP-RI-05: exportar participantes, negocios, ofertas y postulaciones en Excel (CSV) y PDF
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class ExportacionesController : Controller
    {
        private readonly ServicioExportaciones _exportaciones;

        public ExportacionesController(ServicioExportaciones exportaciones)
        {
            _exportaciones = exportaciones;
        }

        // GET: /Admin/Exportaciones
        public IActionResult Index()
        {
            return View();
        }

        // POST: /Admin/Exportaciones/Excel
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Excel(FiltroExportacion filtro)
        {
            var error = Validar(filtro);

            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Index));
            }

            var tabla = await _exportaciones.GenerarAsync(filtro);
            return File(ServicioExportaciones.ExportarCsv(tabla), "text/csv", tabla.NombreArchivo(".csv"));
        }

        // POST: /Admin/Exportaciones/Datos
        // Devuelve la tabla en JSON; el navegador la convierte en PDF con jsPDF
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Datos(FiltroExportacion filtro)
        {
            var error = Validar(filtro);

            if (error != null)
            {
                return BadRequest(new { error });
            }

            var tabla = await _exportaciones.GenerarAsync(filtro);

            return Json(new
            {
                titulo = tabla.Titulo,
                periodo = tabla.Periodo,
                estatus = tabla.Estatus,
                columnas = tabla.Columnas,
                filas = tabla.Filas,
                archivo = tabla.NombreArchivo(".pdf"),
                generado = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            });
        }

        public static string? Validar(FiltroExportacion filtro)
        {
            if (!Enum.IsDefined(filtro.Tipo))
            {
                return "Elige qué quieres exportar.";
            }

            if (filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Desde > filtro.Hasta)
            {
                return "La fecha «Desde» no puede ser posterior a «Hasta».";
            }

            return null;
        }
    }
}
