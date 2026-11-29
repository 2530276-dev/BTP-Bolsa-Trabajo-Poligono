using BTP.Web.Data;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Helpers
{
    // BTP-RN-13, BTP-RN-14 y BTP-RN-15: qué participantes y qué datos puede ver un negocio
    public static class Privacidad
    {
        // BTP-RN-13: aparecen en el buscador solo quienes lo autorizaron y no fueron retirados ni suspendidos
        public static IQueryable<Candidato> VisiblesEnBuscador(IQueryable<Candidato> consulta)
        {
            return consulta.Where(c =>
                c.MostrarPerfilANegocios
                && !c.PerfilRetirado
                && c.Usuario!.MotivoSuspension == null);
        }

        // Negocio aprobado del usuario que inició sesión (o null)
        public static Task<Empresa?> NegocioAprobadoAsync(ApplicationDbContext db, string? usuarioId)
        {
            return db.Empresas.FirstOrDefaultAsync(e =>
                e.UsuarioId == usuarioId && e.Estatus == EstatusEmpresa.Aprobada);
        }

        // BTP-RN-14: el negocio ve el perfil si el participante lo autorizó
        // o si se postuló a una de sus vacantes (esa regla ya existía para el CV)
        public static async Task<bool> NegocioPuedeVerAsync(ApplicationDbContext db, string? usuarioId, Candidato candidato)
        {
            var negocio = await NegocioAprobadoAsync(db, usuarioId);

            if (negocio == null)
            {
                return false;
            }

            var sePostulo = await db.Postulaciones.AnyAsync(p =>
                p.CandidatoId == candidato.Id && p.Vacante!.EmpresaId == negocio.Id);

            if (sePostulo)
            {
                return true;
            }

            var usuario = await db.Users.FirstOrDefaultAsync(u => u.Id == candidato.UsuarioId);

            return candidato.MostrarPerfilANegocios
                && !candidato.PerfilRetirado
                && usuario?.MotivoSuspension == null;
        }
    }
}
