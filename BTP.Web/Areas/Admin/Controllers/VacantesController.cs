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
    // Moderación de vacantes antes de publicarlas
    [Area("Admin")]
    [Authorize(Roles = Roles.Administrador)]
    public class VacantesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IServicioCorreo _correo;

        public VacantesController(ApplicationDbContext context, IServicioCorreo correo)
        {
            _context = context;
            _correo = correo;
        }

        // GET: /Admin/Vacantes?estatus=EnRevision
        public async Task<IActionResult> Index(EstatusVacante? estatus)
        {
            var consulta = _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .Include(v => v.Postulaciones)
                .AsNoTracking();

            if (estatus.HasValue)
            {
                consulta = consulta.Where(v => v.Estatus == estatus);
            }

            ViewBag.Estatus = estatus;

            var vacantes = await consulta
                .OrderBy(v => v.Estatus)
                .ThenByDescending(v => v.FechaPublicacion)
                .ToListAsync();

            return View(vacantes);
        }

        // GET: /Admin/Vacantes/Detalles/5
        public async Task<IActionResult> Detalles(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Categoria)
                .Include(v => v.Postulaciones)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vacante == null)
            {
                return NotFound();
            }

            ViewBag.Rechazo = new RechazoViewModel { Id = vacante.Id, Motivo = vacante.MotivoRechazo ?? string.Empty };
            return View(vacante);
        }

        // POST: /Admin/Vacantes/Publicar/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publicar(int id)
        {
            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vacante == null)
            {
                return NotFound();
            }

            if (vacante.Empresa?.Estatus != EstatusEmpresa.Aprobada)
            {
                TempData["Error"] = "Primero aprueba a la empresa que publica esta vacante.";
                return RedirectToAction(nameof(Detalles), new { id });
            }

            vacante.Estatus = EstatusVacante.Publicada;
            vacante.MotivoRechazo = null;
            vacante.FechaPublicacion = DateTime.Now;
            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                vacante.Empresa!.UsuarioId,
                "Vacante publicada",
                $"«{vacante.Titulo}» ya se ve en el listado de vacantes.",
                $"/Vacantes/Detalles/{vacante.Id}",
                "bi-megaphone");

            await _correo.EnviarAsync(
                vacante.Empresa!.CorreoContacto,
                $"Vacante publicada: {vacante.Titulo}",
                PlantillasCorreo.VacantePublicada(
                    vacante.Empresa.NombreComercial,
                    vacante.Titulo,
                    Url.Action("Detalles", "Vacantes", new { area = "", id = vacante.Id }, Request.Scheme)!));

            TempData["Exito"] = $"La vacante «{vacante.Titulo}» ya está publicada.";
            return RedirectToAction(nameof(Index), new { estatus = EstatusVacante.EnRevision });
        }

        // POST: /Admin/Vacantes/Rechazar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rechazar(RechazoViewModel modelo)
        {
            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .FirstOrDefaultAsync(v => v.Id == modelo.Id);

            if (vacante == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Escribe el motivo para que la empresa pueda corregir la vacante.";
                return RedirectToAction(nameof(Detalles), new { id = modelo.Id });
            }

            vacante.Estatus = EstatusVacante.Rechazada;
            vacante.MotivoRechazo = modelo.Motivo.Trim();
            await _context.SaveChangesAsync();

            await Notificador.AvisarAsync(
                _context,
                vacante.Empresa?.UsuarioId,
                "Tu vacante necesita cambios",
                $"«{vacante.Titulo}». Motivo: {vacante.MotivoRechazo}",
                $"/Vacantes/Editar/{vacante.Id}",
                "bi-exclamation-circle");

            if (vacante.Empresa != null)
            {
                await _correo.EnviarAsync(
                    vacante.Empresa!.CorreoContacto,
                    $"Tu vacante necesita cambios: {vacante.Titulo}",
                    PlantillasCorreo.VacanteRechazada(
                        vacante.Empresa.NombreComercial,
                        vacante.Titulo,
                        vacante.MotivoRechazo,
                        Url.Action("Editar", "Vacantes", new { area = "", id = vacante.Id }, Request.Scheme)!));
            }

            TempData["Exito"] = $"La vacante «{vacante.Titulo}» fue rechazada.";
            return RedirectToAction(nameof(Index), new { estatus = EstatusVacante.EnRevision });
        }

        // GET: /Admin/Vacantes/Eliminar/5
        public async Task<IActionResult> Eliminar(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .Include(v => v.Postulaciones)
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vacante == null)
            {
                return NotFound();
            }

            return View(vacante);
        }

        // POST: /Admin/Vacantes/Eliminar/5
        [HttpPost, ActionName("Eliminar")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarConfirmado(int id)
        {
            var vacante = await _context.Vacantes.FindAsync(id);

            if (vacante != null)
            {
                // Sus postulaciones y entrevistas se borran con ella: primero se encola el borrado en COP
                await ColaCop.EncolarBorradoDeVacanteAsync(_context, vacante.Id);

                _context.Vacantes.Remove(vacante);
                await _context.SaveChangesAsync();
                TempData["Exito"] = "Vacante eliminada.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
