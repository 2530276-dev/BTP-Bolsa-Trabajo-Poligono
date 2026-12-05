using BTP.Web.Data;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // Pone en la cola los envíos a COP. Nunca llama a COP: solo guarda la fila en EnviosCopPendientes
    // y avisa al servicio en segundo plano, así la empresa o el candidato no esperan.
    //
    // Regla: solo se manda a COP lo de candidatos que activaron "Mostrar mis entrevistas en la app COP".
    // La excepción es el borrado al quitar el permiso, que siempre se manda.
    public static class ColaCop
    {
        // Después de agendar, reprogramar o cambiar el estado: PUT si sigue activa o ya se realizó,
        // DELETE si se canceló. No hace nada si el candidato no dio permiso.
        public static async Task EncolarCambioAsync(ApplicationDbContext contexto, Entrevista entrevista)
        {
            var permiso = await TienePermisoAsync(contexto, entrevista.PostulacionId);

            if (!permiso)
            {
                return;
            }

            var operacion = entrevista.Estado == EstadoEntrevista.Cancelada
                ? OperacionCop.Borrar
                : OperacionCop.Guardar;

            await EncolarAsync(contexto, entrevista.Id, operacion);
        }

        // Antes de borrar una vacante (y con ella sus postulaciones y entrevistas): DELETE de las que se compartieron
        public static async Task EncolarBorradoDeVacanteAsync(ApplicationDbContext contexto, int vacanteId)
        {
            var ids = await contexto.Entrevistas
                .Where(e => e.Postulacion!.VacanteId == vacanteId
                    && e.Postulacion!.Candidato!.MostrarEntrevistasEnCop)
                .Select(e => e.Id)
                .ToListAsync();

            foreach (var id in ids)
            {
                await EncolarAsync(contexto, id, OperacionCop.Borrar);
            }
        }

        // Al activar el permiso: PUT de sus entrevistas activas. Al quitarlo: DELETE de todas las suyas.
        public static async Task SincronizarPermisoAsync(ApplicationDbContext contexto, int candidatoId, bool permiso)
        {
            var entrevistas = await contexto.Entrevistas
                .Where(e => e.Postulacion!.CandidatoId == candidatoId)
                .Select(e => new { e.Id, e.Estado })
                .ToListAsync();

            foreach (var entrevista in entrevistas)
            {
                if (permiso)
                {
                    if (ReglasEntrevista.EsActiva(entrevista.Estado))
                    {
                        await EncolarAsync(contexto, entrevista.Id, OperacionCop.Guardar);
                    }
                }
                else if (entrevista.Estado != EstadoEntrevista.Cancelada)
                {
                    // Las canceladas ya se borraron de COP al cancelarse
                    await EncolarAsync(contexto, entrevista.Id, OperacionCop.Borrar);
                }
            }
        }

        // Guarda el envío. Si ya había uno pendiente para la misma entrevista, se reemplaza:
        // gana la última operación (un PUT lleva siempre el estado completo y el DELETE borra).
        public static async Task EncolarAsync(ApplicationDbContext contexto, int entrevistaId, OperacionCop operacion)
        {
            var anteriores = await contexto.EnviosCopPendientes
                .Where(e => e.EntrevistaId == entrevistaId)
                .ToListAsync();

            contexto.EnviosCopPendientes.RemoveRange(anteriores);

            var ahora = DateTime.UtcNow;

            contexto.EnviosCopPendientes.Add(new EnvioCopPendiente
            {
                EntrevistaId = entrevistaId,
                Operacion = operacion,
                Intentos = 0,
                FechaCreacionUtc = ahora,
                ProximoIntentoUtc = ahora,
                LimiteUtc = ahora.AddHours(ProcesadorEnviosCop.HorasMaximasDeReintento)
            });

            await contexto.SaveChangesAsync();

            // Despierta al servicio en segundo plano para que lo mande en unos segundos
            SenalEnviosCop.Avisar();
        }

        private static async Task<bool> TienePermisoAsync(ApplicationDbContext contexto, int postulacionId)
        {
            return await contexto.Postulaciones
                .Where(p => p.Id == postulacionId)
                .Select(p => p.Candidato!.MostrarEntrevistasEnCop)
                .FirstOrDefaultAsync();
        }
    }
}
