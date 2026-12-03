using BTP.Web.Helpers;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BTP.Web.Areas.Admin.Controllers
{
    // Reporte de lo que pasó en la bolsa de trabajo durante un mes
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class ReportesController : Controller
    {
        private readonly ServicioReportes _reportes;

        public ReportesController(ServicioReportes reportes)
        {
            _reportes = reportes;
        }

        // GET: /Admin/Reportes?anio=2026&mes=11
        public async Task<IActionResult> Index(int? anio, int? mes)
        {
            var (anioValido, mesValido) = Periodo(anio, mes);
            var reporte = await _reportes.GenerarAsync(anioValido, mesValido);

            return View(reporte);
        }

        // GET: /Admin/Reportes/ExportarCsv?anio=2026&mes=11
        public async Task<IActionResult> ExportarCsv(int? anio, int? mes)
        {
            var (anioValido, mesValido) = Periodo(anio, mes);
            var reporte = await _reportes.GenerarAsync(anioValido, mesValido);

            var archivo = ServicioReportes.ExportarCsv(reporte);
            return File(archivo, "text/csv", $"Reporte_BTP_{anioValido}-{mesValido:00}.csv");
        }

        // GET: /Admin/Reportes/Empresas                  (todo el historial)
        // GET: /Admin/Reportes/Empresas?periodo=2026-11    (un mes)
        // Cuántas postulaciones recibió cada empresa y a cuántas personas aceptó (Contratado)
        public async Task<IActionResult> Empresas(string? periodo)
        {
            var reporte = await _reportes.EmpresasAsync(ServicioReportes.Periodo(periodo));
            return View(reporte);
        }

        // GET: /Admin/Reportes/Empresa/5?periodo=2026-11
        public async Task<IActionResult> Empresa(int id, string? periodo)
        {
            var reporte = await _reportes.EmpresaAsync(id, ServicioReportes.Periodo(periodo));

            if (reporte == null)
            {
                return NotFound();
            }

            return View(reporte);
        }

        // GET: /Admin/Reportes/EmpresasCsv?periodo=2026-11
        public async Task<IActionResult> EmpresasCsv(string? periodo)
        {
            var elegido = ServicioReportes.Periodo(periodo);
            var reporte = await _reportes.EmpresasAsync(elegido);
            var sufijo = elegido.Todo ? "historial" : elegido.Clave;

            return File(ServicioReportes.ExportarEmpresasCsv(reporte), "text/csv", $"Reporte_empresas_BTP_{sufijo}.csv");
        }

        // Si no se indica un mes válido, usa el mes actual
        private static (int Anio, int Mes) Periodo(int? anio, int? mes)
        {
            var hoy = DateTime.Today;

            if (anio is null || mes is null || mes < 1 || mes > 12 || anio < 2000 || anio > hoy.Year + 1)
            {
                return (hoy.Year, hoy.Month);
            }

            return (anio.Value, mes.Value);
        }
    }
}
