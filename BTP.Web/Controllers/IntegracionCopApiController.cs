using System.Security.Cryptography;
using System.Text;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BTP.Web.Controllers
{
    // Cuerpo que manda COP al pedir una confirmación
    public class SolicitudConfirmacionCop
    {
        // Correo del usuario que tiene la sesión abierta en COP (COP lo toma de su sesión, no lo escribe el usuario)
        public string? CorreoCandidato { get; set; }
    }

    // Respuesta de BTP a COP: el estado con el que quedó la entrevista y un mensaje para mostrar
    public record RespuestaRetornoCop(string Estado, string Mensaje);

    // Camino de regreso COP -> BTP: el candidato toca «Confirmar asistencia» en la app COP
    // y el backend de COP se lo pide a BTP. COP no cambia nada por su cuenta:
    // BTP revisa la clave, que el correo sea del candidato de esa entrevista y que todavía se pueda confirmar;
    // si todo está bien, la confirma igual que el botón de BTP y encola el PUT con el estado nuevo para COP.
    //
    //   POST /integracion/cop/entrevistas/{id}/confirmar
    //   Encabezado: X-Clave-Retorno: {Cop:ClaveRetorno}
    //   Cuerpo:     { "correoCandidato": "rosa@correo.mx" }
    [ApiController]
    [AllowAnonymous]
    [Route("integracion/cop")]
    public class IntegracionCopApiController : ControllerBase
    {
        public const string EncabezadoClave = "X-Clave-Retorno";

        private readonly ApplicationDbContext _context;
        private readonly IServicioCorreo _correo;
        private readonly OpcionesCop _opciones;
        private readonly ILogger<IntegracionCopApiController> _logger;

        public IntegracionCopApiController(
            ApplicationDbContext context,
            IServicioCorreo correo,
            IOptions<OpcionesCop> opciones,
            ILogger<IntegracionCopApiController> logger)
        {
            _context = context;
            _correo = correo;
            _opciones = opciones.Value;
            _logger = logger;
        }

        // POST: /integracion/cop/entrevistas/5/confirmar
        [HttpPost("entrevistas/{id:int}/confirmar")]
        public async Task<IActionResult> Confirmar(int id, [FromBody] SolicitudConfirmacionCop? solicitud)
        {
            // 1. La integración de regreso debe estar configurada
            if (string.IsNullOrWhiteSpace(_opciones.ClaveRetorno))
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new RespuestaRetornoCop(string.Empty, "La confirmación desde COP no está activada en BTP."));
            }

            // 2. Solo COP conoce la clave de retorno
            if (!ClaveValida(Request.Headers[EncabezadoClave].ToString()))
            {
                _logger.LogWarning("Petición de COP rechazada: clave de retorno incorrecta (entrevista {Id})", id);
                return Unauthorized(new RespuestaRetornoCop(string.Empty, "Clave de retorno incorrecta."));
            }

            var correo = (solicitud?.CorreoCandidato ?? string.Empty).Trim();

            if (correo.Length == 0)
            {
                return BadRequest(new RespuestaRetornoCop(string.Empty, "Falta el correo del candidato."));
            }

            // 3. La entrevista debe ser de ese candidato y él debe haber permitido mostrarla en COP.
            //    Si no, se responde igual que si no existiera (no se revela nada).
            var entrevista = await _context.Entrevistas
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Candidato)
                        .ThenInclude(c => c!.Usuario)
                .Include(e => e.Postulacion)
                    .ThenInclude(p => p!.Vacante)
                        .ThenInclude(v => v!.Empresa)
                .FirstOrDefaultAsync(e => e.Id == id);

            var candidato = entrevista?.Postulacion?.Candidato;
            var esSuya = candidato != null
                && candidato.MostrarEntrevistasEnCop
                && string.Equals(candidato.Usuario?.Email?.Trim(), correo, StringComparison.OrdinalIgnoreCase);

            if (entrevista == null || !esSuya)
            {
                return NotFound(new RespuestaRetornoCop(string.Empty, "No se encontró la entrevista."));
            }

            // 4. Si ya estaba confirmada, no se repite el aviso a la empresa
            if (entrevista.Estado == EstadoEntrevista.Confirmada)
            {
                return Ok(new RespuestaRetornoCop(entrevista.Estado.Nombre(), "La entrevista ya estaba confirmada."));
            }

            // 5. Las mismas reglas que el botón de BTP (no cancelada, no realizada, fecha futura)
            if (!ReglasEntrevista.CandidatoPuedeConfirmar(entrevista, HoraMexico.Ahora()))
            {
                return Conflict(new RespuestaRetornoCop(
                    entrevista.Estado.Nombre(),
                    "Esta entrevista ya no se puede confirmar. Revisa los datos en BTP."));
            }

            await RespuestasEntrevista.ConfirmarAsync(
                _context,
                _correo,
                entrevista,
                UrlRevisar(entrevista.PostulacionId),
                desdeCop: true);

            return Ok(new RespuestaRetornoCop(entrevista.Estado.Nombre(), "Asistencia confirmada. La empresa ya lo sabe."));
        }

        // Compara la clave sin revelar por el tiempo de respuesta cuántos caracteres coinciden
        private bool ClaveValida(string recibida)
        {
            var esperada = Encoding.UTF8.GetBytes(_opciones.ClaveRetorno);
            var enviada = Encoding.UTF8.GetBytes(recibida ?? string.Empty);

            return CryptographicOperations.FixedTimeEquals(esperada, enviada);
        }

        private string UrlRevisar(int postulacionId)
        {
            return Url.Action("Revisar", "Postulaciones", new { id = postulacionId }, Request.Scheme)
                ?? $"{_opciones.UrlPublicaBtp.TrimEnd('/')}/Postulaciones/Revisar/{postulacionId}";
        }
    }
}
