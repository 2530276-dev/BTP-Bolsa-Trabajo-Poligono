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
    // Módulo de entrevistas de trabajo.
    // La entrevista es un asunto entre la empresa y el candidato: BTP es el único lugar donde se agenda,
    // cambia, confirma o cancela. El Centro (administrador) no la administra ni la ve.
    // Si el candidato dio permiso, cada cambio se encola para mostrarse en la app COP.
    // La asistencia se confirma SOLO desde la app COP: COP se lo pide a BTP
    // (Controllers/IntegracionCopApiController.cs) y BTP la revisa y la aplica.
    // En BTP el candidato puede pedir otro horario.
    [Authorize]
    public class EntrevistasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IServicioCorreo _correo;

        public EntrevistasController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IServicioCorreo correo)
        {
            _context = context;
            _userManager = userManager;
            _correo = correo;
        }

        // ===================== Empresa =====================

        // GET: /Entrevistas/Agendar?postulacionId=5
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Agendar(int postulacionId)
        {
            var postulacion = await ObtenerPostulacionDeMiEmpresaAsync(postulacionId);

            if (postulacion == null)
            {
                return NotFound();
            }

            var impedimento = ImpedimentoParaAgendar(postulacion);

            if (impedimento != null)
            {
                TempData["Aviso"] = impedimento;
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            var formulario = new EntrevistaFormulario
            {
                PostulacionId = postulacion.Id,
                Fecha = HoraMexico.Hoy().AddDays(1),
                Hora = new TimeOnly(10, 0),
                Lugar = postulacion.Vacante?.Empresa?.Direccion
            };

            return View("Formulario", CrearPagina(postulacion, formulario, null));
        }

        // POST: /Entrevistas/Agendar
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Agendar([Bind(Prefix = "Formulario")] EntrevistaFormulario formulario)
        {
            var postulacion = await ObtenerPostulacionDeMiEmpresaAsync(formulario.PostulacionId);

            if (postulacion == null)
            {
                return NotFound();
            }

            var impedimento = ImpedimentoParaAgendar(postulacion);

            if (impedimento != null)
            {
                TempData["Aviso"] = impedimento;
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            formulario.EntrevistaId = null;
            ValidarFormulario(formulario);

            if (!ModelState.IsValid)
            {
                return View("Formulario", CrearPagina(postulacion, formulario, null));
            }

            var ahora = HoraMexico.Ahora();

            var entrevista = new Entrevista
            {
                PostulacionId = postulacion.Id,
                Estado = EstadoEntrevista.Programada,
                FechaCreacion = ahora,
                FechaActualizacion = ahora
            };

            ReglasEntrevista.Aplicar(formulario, entrevista);
            _context.Entrevistas.Add(entrevista);

            // Una postulación "En revisión" pasa a "Entrevista" al agendarla
            if (postulacion.Estatus == EstatusPostulacion.EnRevision)
            {
                postulacion.Estatus = EstatusPostulacion.Entrevista;
                postulacion.FechaActualizacion = ahora;
            }

            await _context.SaveChangesAsync();

            await AvisarAlCandidatoAsync(
                postulacion,
                entrevista,
                "Tienes una entrevista",
                $"{NombreEmpresa(postulacion)} te invitó a entrevista para «{Puesto(postulacion)}» el {PlantillasCorreoEntrevista.FechaLarga(entrevista)}.",
                $"Entrevista para {Puesto(postulacion)}",
                PlantillasCorreoEntrevista.Agendada(
                    NombreCandidato(postulacion),
                    NombreEmpresa(postulacion),
                    Puesto(postulacion),
                    entrevista,
                    UrlEntrevista(entrevista.Id)));

            await ColaCop.EncolarCambioAsync(_context, entrevista);

            TempData["Exito"] = "Entrevista agendada. Se avisó al candidato por correo.";
            return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
        }

        // GET: /Entrevistas/Reprogramar/5
        [Authorize(Roles = Roles.Empresa)]
        public async Task<IActionResult> Reprogramar(int id)
        {
            var entrevista = await ObtenerEntrevistaDeMiEmpresaAsync(id);

            if (entrevista == null)
            {
                return NotFound();
            }

            var postulacion = entrevista.Postulacion!;

            if (!ReglasEntrevista.EsActiva(entrevista.Estado))
            {
                TempData["Aviso"] = "Esta entrevista ya no se puede reprogramar.";
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            var formulario = new EntrevistaFormulario
            {
                PostulacionId = postulacion.Id,
                EntrevistaId = entrevista.Id,
                Fecha = entrevista.Fecha,
                Hora = entrevista.Hora,
                DuracionMinutos = entrevista.DuracionMinutos,
                Modalidad = entrevista.Modalidad,
                Lugar = entrevista.Lugar,
                Enlace = entrevista.Enlace,
                Notas = entrevista.Notas
            };

            var motivoCandidato = entrevista.Estado == EstadoEntrevista.CambioSolicitado
                ? entrevista.MotivoCambio
                : null;

            return View("Formulario", CrearPagina(postulacion, formulario, motivoCandidato));
        }

        // POST: /Entrevistas/Reprogramar
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reprogramar([Bind(Prefix = "Formulario")] EntrevistaFormulario formulario)
        {
            var entrevista = await ObtenerEntrevistaDeMiEmpresaAsync(formulario.EntrevistaId ?? 0);

            if (entrevista == null)
            {
                return NotFound();
            }

            var postulacion = entrevista.Postulacion!;

            if (!ReglasEntrevista.EsActiva(entrevista.Estado))
            {
                TempData["Aviso"] = "Esta entrevista ya no se puede reprogramar.";
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            formulario.PostulacionId = postulacion.Id;
            ValidarFormulario(formulario);

            if (!ModelState.IsValid)
            {
                var motivoCandidato = entrevista.Estado == EstadoEntrevista.CambioSolicitado
                    ? entrevista.MotivoCambio
                    : null;

                return View("Formulario", CrearPagina(postulacion, formulario, motivoCandidato));
            }

            ReglasEntrevista.Aplicar(formulario, entrevista);

            // Con los datos nuevos el candidato vuelve a confirmar
            entrevista.Estado = EstadoEntrevista.Programada;
            entrevista.ConfirmadaDesdeCop = false;
            entrevista.MotivoCambio = ReglasEntrevista.Motivo(formulario.MotivoCambio);
            entrevista.FechaActualizacion = HoraMexico.Ahora();

            await _context.SaveChangesAsync();

            await AvisarAlCandidatoAsync(
                postulacion,
                entrevista,
                "Tu entrevista cambió",
                $"{NombreEmpresa(postulacion)} reprogramó tu entrevista para «{Puesto(postulacion)}»: {PlantillasCorreoEntrevista.FechaLarga(entrevista)}.",
                $"Tu entrevista para {Puesto(postulacion)} cambió",
                PlantillasCorreoEntrevista.Reprogramada(
                    NombreCandidato(postulacion),
                    NombreEmpresa(postulacion),
                    Puesto(postulacion),
                    entrevista,
                    entrevista.MotivoCambio,
                    UrlEntrevista(entrevista.Id)));

            await ColaCop.EncolarCambioAsync(_context, entrevista);

            TempData["Exito"] = "Entrevista reprogramada. Se avisó al candidato por correo.";
            return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
        }

        // POST: /Entrevistas/Cancelar/5
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancelar(int id, string? motivo)
        {
            var entrevista = await ObtenerEntrevistaDeMiEmpresaAsync(id);

            if (entrevista == null)
            {
                return NotFound();
            }

            var postulacion = entrevista.Postulacion!;
            var motivoLimpio = ReglasEntrevista.Motivo(motivo);

            if (!ReglasEntrevista.EsActiva(entrevista.Estado))
            {
                TempData["Aviso"] = "Esta entrevista ya no se puede cancelar.";
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            if (motivoLimpio == null)
            {
                TempData["Error"] = "Escribe el motivo de la cancelación; el candidato lo verá.";
                return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
            }

            entrevista.Estado = EstadoEntrevista.Cancelada;
            entrevista.MotivoCambio = motivoLimpio;
            entrevista.FechaActualizacion = HoraMexico.Ahora();

            await _context.SaveChangesAsync();

            await AvisarAlCandidatoAsync(
                postulacion,
                entrevista,
                "Tu entrevista se canceló",
                $"{NombreEmpresa(postulacion)} canceló tu entrevista para «{Puesto(postulacion)}». Motivo: {motivoLimpio}",
                $"Tu entrevista para {Puesto(postulacion)} se canceló",
                PlantillasCorreoEntrevista.Cancelada(
                    NombreCandidato(postulacion),
                    NombreEmpresa(postulacion),
                    Puesto(postulacion),
                    entrevista,
                    motivoLimpio,
                    Url.Action("MisPostulaciones", "Postulaciones", null, Request.Scheme)!));

            // Cancelada: se borra de COP
            await ColaCop.EncolarCambioAsync(_context, entrevista);

            TempData["Exito"] = "Entrevista cancelada. Se avisó al candidato por correo.";
            return RedirectToAction("Revisar", "Postulaciones", new { id = postulacion.Id });
        }

        // POST: /Entrevistas/MarcarRealizada/5
        [HttpPost]
        [Authorize(Roles = Roles.Empresa)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarcarRealizada(int id)
        {
            var entrevista = await ObtenerEntrevistaDeMiEmpresaAsync(id);

            if (entrevista == null)
            {
                return NotFound();
            }

            if (!ReglasEntrevista.EmpresaPuedeMarcarRealizada(entrevista, HoraMexico.Ahora()))
            {
                TempData["Aviso"] = "Solo puedes marcarla como realizada después de la fecha y hora de la entrevista.";
                return RedirectToAction("Revisar", "Postulaciones", new { id = entrevista.PostulacionId });
            }

            entrevista.Estado = EstadoEntrevista.Realizada;
            entrevista.FechaActualizacion = HoraMexico.Ahora();

            await _context.SaveChangesAsync();
            await ColaCop.EncolarCambioAsync(_context, entrevista);

            TempData["Exito"] = "Entrevista marcada como realizada. Ya puedes actualizar el estatus de la postulación.";
            return RedirectToAction("Revisar", "Postulaciones", new { id = entrevista.PostulacionId });
        }

        // ===================== Candidato =====================

        // POST: /Entrevistas/PedirCambio/5
        [HttpPost]
        [Authorize(Roles = Roles.Candidato)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PedirCambio(int id, string? motivo)
        {
            var entrevista = await ObtenerEntrevistaDelCandidatoAsync(id);

            if (entrevista == null)
            {
                return NotFound();
            }

            if (!ReglasEntrevista.CandidatoPuedePedirCambio(entrevista, HoraMexico.Ahora()))
            {
                TempData["Aviso"] = "Ya no se puede pedir otro horario para esta entrevista.";
                return RedirectToAction("MisPostulaciones", "Postulaciones");
            }

            var motivoLimpio = ReglasEntrevista.Motivo(motivo);

            if (motivoLimpio == null)
            {
                TempData["Error"] = "Escribe por qué necesitas otro horario; la empresa lo verá.";
                return RedirectToAction("MisPostulaciones", "Postulaciones");
            }

            var postulacion = entrevista.Postulacion!;

            entrevista.Estado = EstadoEntrevista.CambioSolicitado;
            entrevista.MotivoCambio = motivoLimpio;
            entrevista.FechaActualizacion = HoraMexico.Ahora();

            await _context.SaveChangesAsync();

            await AvisarALaEmpresaAsync(
                postulacion,
                "Piden otro horario",
                $"{NombreCandidato(postulacion)} pidió otro horario para la entrevista de «{Puesto(postulacion)}».",
                $"{NombreCandidato(postulacion)} pidió otro horario",
                PlantillasCorreoEntrevista.CambioSolicitado(
                    NombreEmpresa(postulacion),
                    NombreCandidato(postulacion),
                    Puesto(postulacion),
                    entrevista,
                    motivoLimpio,
                    UrlRevisar(postulacion.Id)));

            await ColaCop.EncolarCambioAsync(_context, entrevista);

            TempData["Exito"] = "Enviamos tu solicitud. La empresa te propondrá otro horario.";
            return RedirectToAction("MisPostulaciones", "Postulaciones");
        }

        // ===================== Candidato o empresa =====================

        // GET: /Postulaciones/Entrevista/5
        // Enlace que muestra COP. Pide iniciar sesión y solo la ven el candidato y la empresa de esa entrevista.
        [HttpGet("/Postulaciones/Entrevista/{id:int}")]
        public async Task<IActionResult> Ver(int id)
        {
            var entrevista = await _context.Entrevistas
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Vacante)
                        .ThenInclude(v => v!.Empresa)
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Candidato)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (entrevista == null)
            {
                return NotFound();
            }

            var usuarioId = _userManager.GetUserId(User);
            var postulacion = entrevista.Postulacion!;
            var esCandidato = postulacion.Candidato?.UsuarioId == usuarioId;
            var esEmpresa = postulacion.Vacante?.Empresa?.UsuarioId == usuarioId;

            // A cualquier otra persona (incluido el Centro) se le responde como si no existiera
            if (string.IsNullOrEmpty(usuarioId) || (!esCandidato && !esEmpresa))
            {
                return NotFound();
            }

            var modelo = new EntrevistaDetalleViewModel
            {
                Entrevista = entrevista,
                Empresa = NombreEmpresa(postulacion),
                Puesto = Puesto(postulacion),
                NombreCandidato = NombreCandidato(postulacion),
                EsCandidato = esCandidato,
                EsEmpresa = esEmpresa
            };

            // La asistencia se confirma en COP; la vista explica cómo según el permiso
            ViewData["PermisoCop"] = postulacion.Candidato?.MostrarEntrevistasEnCop ?? false;

            return View(modelo);
        }

        // ===================== Métodos de apoyo =====================

        // Revisa el formulario con las reglas del módulo (fecha futura en hora de México, lugar, enlace...)
        private void ValidarFormulario(EntrevistaFormulario formulario)
        {
            foreach (var (campo, mensaje) in ReglasEntrevista.Validar(formulario, HoraMexico.Ahora()))
            {
                var clave = $"Formulario.{campo}";

                // Evita repetir el mismo aviso que ya puso [Required]
                if (ModelState.TryGetValue(clave, out var estado) && estado != null && estado.Errors.Count > 0)
                {
                    continue;
                }

                ModelState.AddModelError(clave, mensaje);
            }
        }

        // Motivo por el que no se puede agendar, o null si sí se puede
        private static string? ImpedimentoParaAgendar(Postulacion postulacion)
        {
            if (!ReglasEntrevista.PostulacionPermiteAgendar(postulacion.Estatus))
            {
                return "Solo puedes agendar entrevistas en postulaciones «En revisión» o «Entrevista».";
            }

            if (postulacion.Entrevistas.Any(e => ReglasEntrevista.EsActiva(e.Estado)))
            {
                return "Esta postulación ya tiene una entrevista activa. Reprográmala o cancélala primero.";
            }

            return null;
        }

        private EntrevistaFormularioPagina CrearPagina(Postulacion postulacion, EntrevistaFormulario formulario, string? motivoCandidato)
        {
            return new EntrevistaFormularioPagina
            {
                Formulario = formulario,
                NombreCandidato = NombreCandidato(postulacion),
                Puesto = Puesto(postulacion),
                MotivoDelCandidato = motivoCandidato,
                Hoy = HoraMexico.Hoy()
            };
        }

        private async Task AvisarAlCandidatoAsync(
            Postulacion postulacion,
            Entrevista entrevista,
            string tituloAviso,
            string mensajeAviso,
            string asuntoCorreo,
            string htmlCorreo)
        {
            await Notificador.AvisarAsync(
                _context,
                postulacion.Candidato?.UsuarioId,
                tituloAviso,
                mensajeAviso,
                entrevista.Estado == EstadoEntrevista.Cancelada
                    ? "/Postulaciones/MisPostulaciones"
                    : $"/Postulaciones/Entrevista/{entrevista.Id}",
                "bi-calendar-event");

            var correo = postulacion.Candidato?.Usuario?.Email;

            if (!string.IsNullOrEmpty(correo))
            {
                await _correo.EnviarAsync(correo, asuntoCorreo, htmlCorreo);
            }
        }

        private async Task AvisarALaEmpresaAsync(
            Postulacion postulacion,
            string tituloAviso,
            string mensajeAviso,
            string asuntoCorreo,
            string htmlCorreo)
        {
            var empresa = postulacion.Vacante?.Empresa;

            await Notificador.AvisarAsync(
                _context,
                empresa?.UsuarioId,
                tituloAviso,
                mensajeAviso,
                $"/Postulaciones/Revisar/{postulacion.Id}",
                "bi-calendar-check");

            if (!string.IsNullOrEmpty(empresa?.CorreoContacto))
            {
                await _correo.EnviarAsync(empresa.CorreoContacto, asuntoCorreo, htmlCorreo);
            }
        }

        private string UrlEntrevista(int entrevistaId)
        {
            return Url.Action(nameof(Ver), "Entrevistas", new { id = entrevistaId }, Request.Scheme)!;
        }

        private string UrlRevisar(int postulacionId)
        {
            return Url.Action("Revisar", "Postulaciones", new { id = postulacionId }, Request.Scheme)!;
        }

        private static string NombreEmpresa(Postulacion postulacion) =>
            postulacion.Vacante?.Empresa?.NombreComercial ?? "La empresa";

        private static string Puesto(Postulacion postulacion) =>
            postulacion.Vacante?.Titulo ?? "la vacante";

        private static string NombreCandidato(Postulacion postulacion) =>
            postulacion.Candidato?.NombreCompleto ?? "El candidato";

        // Postulación a una vacante de la empresa con sesión iniciada (con sus entrevistas)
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

        // Entrevista de una postulación a una vacante de la empresa con sesión iniciada
        private async Task<Entrevista?> ObtenerEntrevistaDeMiEmpresaAsync(int id)
        {
            var usuarioId = _userManager.GetUserId(User);

            return await ConDatos()
                .FirstOrDefaultAsync(e => e.Id == id && e.Postulacion!.Vacante!.Empresa!.UsuarioId == usuarioId);
        }

        // Entrevista del candidato con sesión iniciada
        private async Task<Entrevista?> ObtenerEntrevistaDelCandidatoAsync(int id)
        {
            var usuarioId = _userManager.GetUserId(User);

            return await ConDatos()
                .FirstOrDefaultAsync(e => e.Id == id && e.Postulacion!.Candidato!.UsuarioId == usuarioId);
        }

        private IQueryable<Entrevista> ConDatos()
        {
            return _context.Entrevistas
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Candidato)
                        .ThenInclude(c => c!.Usuario)
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Vacante)
                        .ThenInclude(v => v!.Empresa);
        }
    }
}
