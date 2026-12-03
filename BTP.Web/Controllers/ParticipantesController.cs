using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Controllers
{
    // BTP-RN-13, BTP-RN-14, BTP-RN-15 y BTP-RI-06:
    // los negocios aprobados buscan participantes, ven su perfil y los contactan.
    [Authorize(Roles = Roles.Empresa)]
    public class ParticipantesController : Controller
    {
        private const int ParticipantesPorPagina = 10;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IServicioCorreo _correo;

        public ParticipantesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IServicioCorreo correo)
        {
            _context = context;
            _userManager = userManager;
            _correo = correo;
        }

        // GET: /Participantes
        // BTP-RN-13: buscar por taller cursado y habilidad, con paginación
        public async Task<IActionResult> Index(BuscarParticipantesViewModel filtro)
        {
            var negocio = await Privacidad.NegocioAprobadoAsync(_context, _userManager.GetUserId(User));

            if (negocio == null)
            {
                TempData["Aviso"] = "El buscador de participantes se activa cuando el Centro aprueba los datos de tu negocio.";
                return RedirectToAction("Perfil", "Empresas");
            }

            // Privacidad: solo quienes lo autorizaron y no fueron retirados ni suspendidos
            var consulta = Privacidad.VisiblesEnBuscador(_context.Candidatos.AsNoTracking());

            if (filtro.TallerId.HasValue)
            {
                var tallerId = filtro.TallerId.Value;
                consulta = consulta.Where(c => c.TalleresCursados.Any(t => t.CategoriaId == tallerId));
            }

            if (!string.IsNullOrWhiteSpace(filtro.Habilidad))
            {
                // Sin distinguir mayúsculas: PostgreSQL sí las distingue al buscar
                var habilidad = filtro.Habilidad.Trim().ToLower();
                consulta = consulta.Where(c =>
                    (c.Habilidades != null && c.Habilidades.ToLower().Contains(habilidad))
                    || (c.ExperienciaLaboral != null && c.ExperienciaLaboral.ToLower().Contains(habilidad)));
            }

            if (filtro.Horario.HasValue && filtro.Horario != Horario.Ninguno)
            {
                var franja = filtro.Horario.Value;
                consulta = consulta.Where(c => (c.Disponibilidad & franja) == franja);
            }

            filtro.TotalResultados = await consulta.CountAsync();
            filtro.TotalPaginas = Math.Max(1, (int)Math.Ceiling(filtro.TotalResultados / (double)ParticipantesPorPagina));
            filtro.Pagina = Math.Clamp(filtro.Pagina, 1, filtro.TotalPaginas);

            filtro.Resultados = await consulta
                .OrderBy(c => c.NombreCompleto)
                .Skip((filtro.Pagina - 1) * ParticipantesPorPagina)
                .Take(ParticipantesPorPagina)
                .Select(c => new ParticipanteResumen
                {
                    Id = c.Id,
                    NombreCompleto = c.NombreCompleto,
                    Colonia = c.Colonia,
                    Habilidades = c.Habilidades,
                    Disponibilidad = c.Disponibilidad,
                    Talleres = c.TalleresCursados
                        .Select(t => t.Categoria!.Nombre)
                        .ToList(),
                    ConstanciasVerificadas = c.Constancias.Count(k => k.Estatus == EstatusConstancia.Verificada),
                    Fotos = c.Fotos.Count
                })
                .ToListAsync();

            ViewBag.Talleres = new SelectList(
                await _context.Categorias.Where(c => !c.Inactivo).OrderBy(c => c.Nombre).ToListAsync(),
                "Id",
                "Nombre",
                filtro.TallerId);

            return View(filtro);
        }

        // GET: /Participantes/Perfil/5
        // BTP-RN-14: perfil completo con talleres, habilidades, disponibilidad, constancias verificadas y portafolio
        public async Task<IActionResult> Perfil(int id)
        {
            var modelo = await ArmarPerfilAsync(id);

            // Si no puede verlo, se responde igual que si no existiera (no se revela nada)
            return modelo == null ? NotFound() : View(modelo);
        }

        // POST: /Participantes/Contactar
        // BTP-RN-15: manda un mensaje al participante por correo sin mostrarle su correo al negocio
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contactar([Bind(Prefix = "Contacto")] ContactarParticipanteViewModel datos)
        {
            var modelo = await ArmarPerfilAsync(datos.CandidatoId);

            if (modelo == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                modelo.Contacto = datos;
                return View(nameof(Perfil), modelo);
            }

            var negocio = (await Privacidad.NegocioAprobadoAsync(_context, _userManager.GetUserId(User)))!;
            var usuarioParticipante = await _userManager.FindByIdAsync(modelo.Candidato.UsuarioId);

            if (string.IsNullOrEmpty(usuarioParticipante?.Email))
            {
                TempData["Error"] = "No pudimos enviar el mensaje. Intenta más tarde.";
                return RedirectToAction(nameof(Perfil), new { id = datos.CandidatoId });
            }

            // Aviso en la campanita del participante
            await Notificador.AvisarAsync(
                _context,
                usuarioParticipante.Id,
                $"{negocio.NombreComercial} quiere contactarte",
                "Te envió un mensaje a tu correo con sus datos de contacto.",
                $"/Empresas/Detalles/{negocio.Id}",
                "bi-chat-dots");

            await _correo.EnviarAsync(
                usuarioParticipante.Email,
                $"{negocio.NombreComercial} quiere contactarte (BTP)",
                PlantillasCorreo.MensajeDeNegocio(
                    modelo.Candidato.NombreCompleto,
                    negocio.NombreComercial,
                    negocio.PersonaContacto,
                    negocio.Telefono,
                    negocio.CorreoContacto,
                    datos.Mensaje.Trim(),
                    Url.Action("Detalles", "Empresas", new { id = negocio.Id }, Request?.Scheme ?? "https") ?? "/Empresas"));

            TempData["Exito"] = $"Tu mensaje se envió a {modelo.Candidato.NombreCompleto}. Si le interesa, te escribirá a {negocio.CorreoContacto}.";
            TempData["BorradorEnviado"] = $"contactar-{datos.CandidatoId}";
            return RedirectToAction(nameof(Perfil), new { id = datos.CandidatoId });
        }

        // Arma el perfil solo si el negocio tiene permiso de verlo (si no, devuelve null)
        private async Task<PerfilParticipanteViewModel?> ArmarPerfilAsync(int candidatoId)
        {
            var usuarioId = _userManager.GetUserId(User);
            var candidato = await _context.Candidatos
                .Include(c => c.Usuario)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == candidatoId);

            if (candidato == null || !await Privacidad.NegocioPuedeVerAsync(_context, usuarioId, candidato))
            {
                return null;
            }

            var negocio = await Privacidad.NegocioAprobadoAsync(_context, usuarioId);

            return new PerfilParticipanteViewModel
            {
                Candidato = candidato,
                Talleres = await _context.TalleresCursados
                    .Where(t => t.CandidatoId == candidato.Id)
                    .Select(t => t.Categoria!)
                    .OrderBy(c => c.Nombre)
                    .ToListAsync(),
                ConstanciasVerificadas = await _context.Constancias
                    .Include(c => c.Categoria)
                    .Where(c => c.CandidatoId == candidato.Id && c.Estatus == EstatusConstancia.Verificada)
                    .AsNoTracking()
                    .ToListAsync(),
                Fotos = await _context.FotosPortafolio
                    .Where(f => f.CandidatoId == candidato.Id)
                    .OrderByDescending(f => f.FechaSubida)
                    .AsNoTracking()
                    .ToListAsync(),

                // BTP-RI-06: solo los datos de contacto autorizados
                Telefono = candidato.MostrarTelefono ? candidato.Telefono : null,
                Correo = candidato.MostrarCorreo ? candidato.Usuario?.Email : null,

                PuedeVerCv = !string.IsNullOrEmpty(candidato.CvRuta)
                    && await _context.Postulaciones.AnyAsync(p => p.CandidatoId == candidato.Id && p.Vacante!.EmpresaId == negocio!.Id),

                Contacto = new ContactarParticipanteViewModel { CandidatoId = candidato.Id }
            };
        }
    }
}
