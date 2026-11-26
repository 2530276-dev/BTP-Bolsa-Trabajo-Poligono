using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Areas.Admin.Controllers
{
    // Panel principal del administrador del Centro (resumen y pendientes)
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class PanelController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PanelController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Panel
        public async Task<IActionResult> Index()
        {
            var modelo = new PanelViewModel
            {
                EmpresasPendientes = await _context.Empresas.CountAsync(e => e.Estatus == EstatusEmpresa.Pendiente),
                EmpresasAprobadas = await _context.Empresas.CountAsync(e => e.Estatus == EstatusEmpresa.Aprobada),
                VacantesEnRevision = await _context.Vacantes.CountAsync(v => v.Estatus == EstatusVacante.EnRevision),
                VacantesPublicadas = await _context.Vacantes.CountAsync(v => v.Estatus == EstatusVacante.Publicada),
                Candidatos = await _context.Candidatos.CountAsync(),
                Postulaciones = await _context.Postulaciones.CountAsync(),
                Contrataciones = await _context.Postulaciones.CountAsync(p => p.Estatus == EstatusPostulacion.Contratado),

                UltimasEmpresasPendientes = await _context.Empresas
                    .Where(e => e.Estatus == EstatusEmpresa.Pendiente)
                    .OrderBy(e => e.FechaRegistro)
                    .Take(5)
                    .AsNoTracking()
                    .ToListAsync(),

                UltimasVacantesEnRevision = await _context.Vacantes
                    .Include(v => v.Empresa)
                    .Where(v => v.Estatus == EstatusVacante.EnRevision)
                    .OrderBy(v => v.FechaPublicacion)
                    .Take(5)
                    .AsNoTracking()
                    .ToListAsync()
            };

            // Postulaciones por categoría (para la gráfica de barras)
            var porCategoria = await _context.Postulaciones
                .GroupBy(p => p.Vacante!.CategoriaId)
                .Select(g => new { CategoriaId = g.Key, Total = g.Count() })
                .ToListAsync();

            var categorias = await _context.Categorias.AsNoTracking().ToListAsync();

            modelo.PostulacionesPorCategoria = categorias
                .Select(c => new CategoriaConteo
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Icono = c.Icono,
                    Total = porCategoria.FirstOrDefault(x => x.CategoriaId == c.Id)?.Total ?? 0
                })
                .OrderByDescending(c => c.Total)
                .ThenBy(c => c.Nombre)
                .ToList();

            // Postulaciones por estatus
            var porEstatus = await _context.Postulaciones
                .GroupBy(p => p.Estatus)
                .Select(g => new { Estatus = g.Key, Total = g.Count() })
                .ToListAsync();

            foreach (var estatus in Enum.GetValues<EstatusPostulacion>())
            {
                modelo.PostulacionesPorEstatus[estatus] = porEstatus.FirstOrDefault(x => x.Estatus == estatus)?.Total ?? 0;
            }

            return View(modelo);
        }
    }
}
