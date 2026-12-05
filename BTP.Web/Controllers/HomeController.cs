using System.Diagnostics;
using BTP.Web.Data;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: / (página de inicio)
        public async Task<IActionResult> Index()
        {
            var hoy = DateTime.Today;

            var vigentes = _context.Vacantes
                .Where(v => v.Estatus == EstatusVacante.Publicada && (v.FechaCierre == null || v.FechaCierre >= hoy));

            var modelo = new InicioViewModel
            {
                VacantesActivas = await vigentes.CountAsync(),
                EmpresasAprobadas = await _context.Empresas.CountAsync(e => e.Estatus == EstatusEmpresa.Aprobada),
                Candidatos = await _context.Candidatos.CountAsync(),
                Contrataciones = await _context.Postulaciones.CountAsync(p => p.Estatus == EstatusPostulacion.Contratado),

                UltimasVacantes = await vigentes
                    .Include(v => v.Empresa)
                    .Include(v => v.Categoria)
                    .OrderByDescending(v => v.FechaPublicacion)
                    .Take(6)
                    .AsNoTracking()
                    .ToListAsync(),

                Categorias = await _context.Categorias
                    .Where(c => !c.Inactivo)
                    .OrderBy(c => c.Nombre)
                    .Select(c => new CategoriaConteo
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Icono = c.Icono,
                        Total = c.Vacantes.Count(v => v.Estatus == EstatusVacante.Publicada && (v.FechaCierre == null || v.FechaCierre >= hoy))
                    })
                    .ToListAsync()
            };

            return View(modelo);
        }

        // GET: /Home/AcercaDe
        public IActionResult AcercaDe()
        {
            return View();
        }

        // GET: /app-cop
        // Página para descargar o abrir COP (Citas Oficiales Polígono), la app de citas del mismo Centro
        [HttpGet("/app-cop")]
        public IActionResult AppCop()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
