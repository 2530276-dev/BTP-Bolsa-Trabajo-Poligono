using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Web.Services
{
    // Respuestas del candidato a una entrevista.
    // La confirmación de asistencia llega solo desde la app COP (Controllers/IntegracionCopApiController.cs).
    public static class RespuestasEntrevista
    {
        // Marca la entrevista como confirmada, avisa a la empresa (campanita y correo)
        // y encola el PUT para que COP muestre el estado nuevo.
        // Quien llama ya revisó que el candidato es el dueño y que se puede confirmar.
        public static async Task ConfirmarAsync(
            ApplicationDbContext contexto,
            IServicioCorreo correo,
            Entrevista entrevista,
            string urlRevisar,
            bool desdeCop)
        {
            var postulacion = entrevista.Postulacion!;
            var empresa = postulacion.Vacante?.Empresa;
            var candidato = postulacion.Candidato?.NombreCompleto ?? "El candidato";
            var puesto = postulacion.Vacante?.Titulo ?? "la vacante";

            entrevista.Estado = EstadoEntrevista.Confirmada;
            entrevista.ConfirmadaDesdeCop = desdeCop;
            entrevista.FechaActualizacion = HoraMexico.Ahora();

            await contexto.SaveChangesAsync();

            await Notificador.AvisarAsync(
                contexto,
                empresa?.UsuarioId,
                "Entrevista confirmada",
                $"{candidato} confirmó la entrevista para «{puesto}».",
                $"/Postulaciones/Revisar/{postulacion.Id}",
                "bi-calendar-check");

            if (!string.IsNullOrEmpty(empresa?.CorreoContacto))
            {
                await correo.EnviarAsync(
                    empresa.CorreoContacto,
                    $"{candidato} confirmó la entrevista",
                    PlantillasCorreoEntrevista.Confirmada(
                        empresa.NombreComercial,
                        candidato,
                        puesto,
                        entrevista,
                        urlRevisar));
            }

            await ColaCop.EncolarCambioAsync(contexto, entrevista);
        }
    }
}
