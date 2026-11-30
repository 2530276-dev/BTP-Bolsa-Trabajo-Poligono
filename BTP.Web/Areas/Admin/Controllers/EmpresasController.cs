using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Areas.Admin.Controllers
{
    // Validación de empresas por parte del Centro
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class EmpresasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IServicioCorreo _correo;

        public EmpresasController(ApplicationDbContext context, IServicioCorreo correo)
        {
            _context = context;
            _correo = correo;
        }

        // GET: /Admin/Empresas?estatus=Pendiente
        public async Task<IActionResult> Index(EstatusEmpresa? estatus)
        {
            var consulta = _context.Empresas
                .Include(e => e.Usuario)
                .Include(e => e.Vacantes)
                .AsNoTracking();

            if (estatus.HasValue)
            {
                consulta = consulta.Where(e => e.Estatus == estatus);
            }

            ViewBag.Estatus = estatus;

            var empresas = await consulta
                .OrderBy(e => e.Estatus)
                .ThenByDescending(e => e.FechaRegistro)
                .ToListAsync();

            return View(empresas);
        }

        // GET: /Admin/Empresas/Detalles/5
        public async Task<IActionResult> Detalles(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var empresa = await _context.Empresas
                .Include(e => e.Usuario)
                .Include(e => e.Vacantes)
                    .ThenInclude(v => v.Categoria)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (empresa == null)
            {
                return NotFound();
            }

            ViewBag.Rechazo = new RechazoViewModel { Id = empresa.Id, Motivo = empresa.MotivoRechazo ?? string.Empty };
            return View(empresa);
        }

        // POST: /Admin/Empresas/Aprobar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aprobar(int id)
        {
            var empresa = await _context.Empresas.FindAsync(id);

            if (empresa == null)
            {
                return NotFound();
            }

            empresa.Estatus = EstatusEmpresa.Aprobada;
            empresa.MotivoRechazo = null;
            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                empresa.UsuarioId,
                "Tu empresa fue aprobada",
                $"El Centro validó a «{empresa.NombreComercial}». Ya puedes publicar vacantes.",
                "/Vacantes/Crear",
                "bi-building-check");

            await _correo.EnviarAsync(
                empresa.CorreoContacto,
                "Tu empresa fue aprobada en BTP",
                PlantillasCorreo.EmpresaAprobada(
                    empresa.NombreComercial,
                    Url.Action("Crear", "Vacantes", new { area = "" }, Request.Scheme)!));

            TempData["Exito"] = $"«{empresa.NombreComercial}» fue aprobada y ya puede publicar vacantes.";
            return RedirectToAction(nameof(Index), new { estatus = EstatusEmpresa.Pendiente });
        }

        // POST: /Admin/Empresas/Rechazar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rechazar(RechazoViewModel modelo)
        {
            var empresa = await _context.Empresas.FindAsync(modelo.Id);

            if (empresa == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Escribe el motivo del rechazo para que la empresa pueda corregirlo.";
                return RedirectToAction(nameof(Detalles), new { id = modelo.Id });
            }

            empresa.Estatus = EstatusEmpresa.Rechazada;
            empresa.MotivoRechazo = modelo.Motivo.Trim();

            // Sus vacantes publicadas dejan de mostrarse
            var vacantes = await _context.Vacantes
                .Where(v => v.EmpresaId == empresa.Id && v.Estatus == EstatusVacante.Publicada)
                .ToListAsync();

            foreach (var vacante in vacantes)
            {
                vacante.Estatus = EstatusVacante.EnRevision;
            }

            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                empresa.UsuarioId,
                "Revisa los datos de tu empresa",
                $"Motivo: {empresa.MotivoRechazo}",
                "/Empresas/Perfil",
                "bi-exclamation-circle");

            await _correo.EnviarAsync(
                empresa.CorreoContacto,
                "Revisa los datos de tu empresa en BTP",
                PlantillasCorreo.EmpresaRechazada(
                    empresa.NombreComercial,
                    empresa.MotivoRechazo,
                    Url.Action("Perfil", "Empresas", new { area = "" }, Request.Scheme)!));

            TempData["Exito"] = $"«{empresa.NombreComercial}» fue rechazada.";
            return RedirectToAction(nameof(Index));
        }
    }
}
