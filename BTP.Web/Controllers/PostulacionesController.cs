using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // Módulo de postulaciones: los candidatos se postulan y las empresas dan seguimiento
    [Authorize]
    public class PostulacionesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IServicioCorreo _correo;

        public PostulacionesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IServicioCorreo correo)
        {
            _context = context;
            _userManager = userManager;
            _correo = correo;
        }

        // ===== Candidato =====

        // POST: /Postulaciones/Postular
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Postular(int vacanteId, string? mensaje)
        {
            var candidato = await ObtenerCandidatoActualAsync();

            if (candidato == null)
            {
                TempData["Aviso"] = "Completa tu perfil antes de postularte.";
                return RedirectToAction("Perfil", "Candidatos");
            }

            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .FirstOrDefaultAsync(v => v.Id == vacanteId);

            if (vacante == null || !vacante.EstaVigente)
            {
                TempData["Error"] = "Esta vacante ya no recibe postulaciones.";
                return RedirectToAction("Index", "Vacantes");
            }

            var yaPostulado = await _context.Postulaciones
                .AnyAsync(p => p.VacanteId == vacanteId && p.CandidatoId == candidato.Id);

            if (yaPostulado)
            {
                TempData["Aviso"] = "Ya te habías postulado a esta vacante.";
                return RedirectToAction("Detalles", "Vacantes", new { id = vacanteId });
            }

            if (mensaje != null && mensaje.Length > 1000)
            {
                mensaje = mensaje[..1000];
            }

            var postulacion = new Postulacion
            {
                VacanteId = vacanteId,
                CandidatoId = candidato.Id,
                Mensaje = string.IsNullOrWhiteSpace(mensaje) ? null : mensaje.Trim(),
                Estatus = EstatusPostulacion.Enviada,
                FechaPostulacion = DateTime.Now,
                FechaActualizacion = DateTime.Now
            };

            _context.Postulaciones.Add(postulacion);
            await _context.SaveChangesAsync();

            // Aviso en la campanita de la empresa
            await Notificador.AvisarAsync(
                _context,
                vacante.Empresa?.UsuarioId,
                "Nueva postulación",
                $"{candidato.NombreCompleto} se postuló a «{vacante.Titulo}».",
                $"/Postulaciones/Revisar/{postulacion.Id}",
                "bi-person-plus");

            // Aviso por correo a la empresa
            if (vacante.Empresa != null)
            {
                await _correo.EnviarAsync(
                    vacante.Empresa.CorreoContacto,
                    $"Nueva postulación: {vacante.Titulo}",
                    PlantillasCorreo.NuevaPostulacion(
                        vacante.Empresa.NombreComercial,
                        vacante.Titulo,
                        candidato.NombreCompleto,
                        Url.Action(nameof(Revisar), "Postulaciones", new { id = postulacion.Id }, Request.Scheme)!));
            }

            TempData["Exito"] = "¡Postulación enviada! Puedes ver su avance en «Mis postulaciones».";
            TempData["BorradorEnviado"] = $"postular-{vacante.Id}";
            return RedirectToAction(nameof(MisPostulaciones));
        }

        // GET: /Postulaciones/MisPostulaciones
        [Authorize(Roles = Roles.Candidato)]
        public async Task<IActionResult> MisPostulaciones()
        {
            var candidato = await ObtenerCandidatoActualAsync();

            if (candidato == null)
            {
                TempData["Aviso"] = "Completa tu perfil para empezar a postularte.";
                return RedirectToAction("Perfil", "Candidatos");
            }

            var postulaciones = await _context.Postulaciones
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Empresa)
                .Include(p => p.Entrevistas)
                .Where(p => p.CandidatoId == candidato.Id)
                .OrderByDescending(p => p.FechaPostulacion)
                .AsNoTracking()
                .ToListAsync();

            // Módulo de entrevistas: la asistencia se confirma en COP; la vista explica cómo según el permiso
            ViewData["PermisoCop"] = candidato.MostrarEntrevistasEnCop;

            return View(postulaciones);
        }

        // POST: /Postulaciones/Retirar/5
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Retirar(int id)
        {
            var candidato = await ObtenerCandidatoActualAsync();

            var postulacion = await _context.Postulaciones
                .FirstOrDefaultAsync(p => p.Id == id && candidato != null && p.CandidatoId == candidato.Id);

            if (postulacion == null)
            {
                return NotFound();
            }

            if (postulacion.Estatus is EstatusPostulacion.Enviada or EstatusPostulacion.EnRevision)
            {
                postulacion.Estatus = EstatusPostulacion.Retirada;
                postulacion.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["Exito"] = "Retiraste tu postulación.";
            }
            else
            {
                TempData["Aviso"] = "Esta postulación ya no se puede retirar.";
            }

            return RedirectToAction(nameof(MisPostulaciones));
        }

        // ===== Empresa =====

        // GET: /Postulaciones/Candidatos/5  (postulantes de una vacante)
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Candidatos(int id)
        {
            var usuarioId = _userManager.GetUserId(User);

            var vacante = await _context.Vacantes
                .Include(v => v.Empresa)
                .FirstOrDefaultAsync(v => v.Id == id && v.Empresa!.UsuarioId == usuarioId);

            if (vacante == null)
            {
                return NotFound();
            }

            ViewBag.Vacante = vacante;

            var postulaciones = await _context.Postulaciones
                .Include(p => p.Candidato)
                .Where(p => p.VacanteId == id)
                .OrderBy(p => p.Estatus)
                .ThenByDescending(p => p.FechaPostulacion)
                .AsNoTracking()
                .ToListAsync();

            return View(postulaciones);
        }

        // GET: /Postulaciones/Revisar/5  (detalle de un postulante)
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Revisar(int id)
        {
            var postulacion = await ObtenerPostulacionDeMiEmpresaAsync(id);

            if (postulacion == null)
            {
                return NotFound();
            }

            // Al abrirla por primera vez pasa a "En revisión"
            if (postulacion.Estatus == EstatusPostulacion.Enviada)
            {
                postulacion.Estatus = EstatusPostulacion.EnRevision;
                postulacion.FechaActualizacion = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            ViewBag.Formulario = new CambiarEstatusViewModel
            {
                PostulacionId = postulacion.Id,
                Estatus = postulacion.Estatus,
                NotasEmpresa = postulacion.NotasEmpresa
            };

            return View(postulacion);
        }

        // POST: /Postulaciones/CambiarEstatus
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstatus(CambiarEstatusViewModel modelo)
        {
            var postulacion = await ObtenerPostulacionDeMiEmpresaAsync(modelo.PostulacionId);

            if (postulacion == null)
            {
                return NotFound();
            }

            if (postulacion.Estatus == EstatusPostulacion.Retirada)
            {
                TempData["Aviso"] = "El candidato retiró esta postulación.";
                return RedirectToAction(nameof(Revisar), new { id = postulacion.Id });
            }

            if (!ModelState.IsValid || modelo.Estatus == EstatusPostulacion.Retirada)
            {
                TempData["Error"] = "Revisa los datos del formulario.";
                return RedirectToAction(nameof(Revisar), new { id = postulacion.Id });
            }

            postulacion.Estatus = modelo.Estatus;
            postulacion.NotasEmpresa = modelo.NotasEmpresa?.Trim();
            postulacion.FechaActualizacion = DateTime.Now;

            // Módulo de entrevistas: si la postulación se cierra como "No seleccionado",
            // la entrevista que seguía activa se cancela (y se borra de COP si el candidato la compartía)
            var entrevistasCanceladas = new List<Entrevista>();

            if (modelo.Estatus == EstatusPostulacion.NoSeleccionado)
            {
                foreach (var entrevista in postulacion.Entrevistas.Where(e => ReglasEntrevista.EsActiva(e.Estado)))
                {
                    entrevista.Estado = EstadoEntrevista.Cancelada;
                    entrevista.MotivoCambio = "La postulación se cerró como «No seleccionado».";
                    entrevista.FechaActualizacion = HoraMexico.Ahora();
                    entrevistasCanceladas.Add(entrevista);
                }
            }

            await _context.SaveChangesAsync();

            foreach (var entrevista in entrevistasCanceladas)
            {
                await ColaCop.EncolarCambioAsync(_context, entrevista);
            }

            // Aviso en la campanita del candidato
            await Notificador.AvisarAsync(
                _context,
                postulacion.Candidato?.UsuarioId,
                $"Tu postulación: {modelo.Estatus.Nombre()}",
                $"«{postulacion.Vacante?.Titulo}» de {postulacion.Vacante?.Empresa?.NombreComercial} cambió a «{modelo.Estatus.Nombre()}».",
                "/Postulaciones/MisPostulaciones",
                "bi-send-check");

            // Aviso por correo al candidato
            var correoCandidato = postulacion.Candidato?.Usuario?.Email;

            if (!string.IsNullOrEmpty(correoCandidato))
            {
                await _correo.EnviarAsync(
                    correoCandidato,
                    $"Tu postulación a {postulacion.Vacante?.Titulo}: {modelo.Estatus.Nombre()}",
                    PlantillasCorreo.CambioEstatus(
                        postulacion.Candidato!.NombreCompleto,
                        postulacion.Vacante?.Titulo ?? string.Empty,
                        postulacion.Vacante?.Empresa?.NombreComercial ?? string.Empty,
                        modelo.Estatus,
                        postulacion.NotasEmpresa,
                        Url.Action(nameof(MisPostulaciones), "Postulaciones", null, Request.Scheme)!));
            }

            TempData["Exito"] = $"Estatus actualizado a «{modelo.Estatus.Nombre()}». Se avisó al candidato por correo.";
            return RedirectToAction(nameof(Candidatos), new { id = postulacion.VacanteId });
        }

        // ----- Métodos de apoyo -----

        private async Task<Candidato?> ObtenerCandidatoActualAsync()
        {
            var usuarioId = _userManager.GetUserId(User);
            return await _context.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
        }

        private async Task<Postulacion?> ObtenerPostulacionDeMiEmpresaAsync(int id)
        {
            var usuarioId = _userManager.GetUserId(User);

            return await _context.Postulaciones
                .Include(p => p.Candidato)
                    .ThenInclude(c => c!.Usuario)
                .Include(p => p.Vacante)
                    .ThenInclude(v => v!.Empresa)
                .Include(p => p.Entrevistas)
                .FirstOrDefaultAsync(p => p.Id == id && p.Vacante!.Empresa!.UsuarioId == usuarioId);
        }
    }
}
