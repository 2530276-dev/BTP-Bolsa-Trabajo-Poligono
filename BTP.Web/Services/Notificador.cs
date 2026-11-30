using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Services
{
    // Crea los avisos de la campanita del encabezado.
    // Se llama en los mismos momentos en que el sistema manda un correo
    // (postulaciones, validaciones del Centro, mensajes de negocios)
    // y cuando algo nuevo queda pendiente de revisión para el administrador.
    public static class Notificador
    {
        // Cuántos avisos se muestran en la lista de la campanita
        public const int MaximoEnLista = 10;

        private const int LargoTitulo = 120;
        private const int LargoMensaje = 300;
        private const int LargoUrl = 300;

        // Aviso para un usuario
        public static async Task AvisarAsync(
            ApplicationDbContext contexto,
            string? usuarioId,
            string titulo,
            string mensaje,
            string? url,
            string icono = "bi-bell")
        {
            if (string.IsNullOrEmpty(usuarioId))
            {
                return;
            }

            contexto.Notificaciones.Add(Crear(usuarioId, titulo, mensaje, url, icono));
            await contexto.SaveChangesAsync();
        }

        // Aviso para todas las cuentas de administrador del Centro
        public static async Task AvisarAdministradoresAsync(
            ApplicationDbContext contexto,
            string titulo,
            string mensaje,
            string? url,
            string icono = "bi-bell")
        {
            var administradores = await (
                from usuarioRol in contexto.UserRoles
                join rol in contexto.Roles on usuarioRol.RoleId equals rol.Id
                where rol.Name == Roles.Administrador
                select usuarioRol.UserId)
                .Distinct()
                .ToListAsync();

            if (administradores.Count == 0)
            {
                return;
            }

            foreach (var usuarioId in administradores)
            {
                contexto.Notificaciones.Add(Crear(usuarioId, titulo, mensaje, url, icono));
            }

            await contexto.SaveChangesAsync();
        }

        // Cuántos avisos sin leer tiene el usuario
        public static Task<int> ContarNoLeidasAsync(ApplicationDbContext contexto, string usuarioId)
        {
            return contexto.Notificaciones
                .CountAsync(n => n.UsuarioId == usuarioId && !n.Leida);
        }

        // Los avisos más recientes del usuario
        public static Task<List<Notificacion>> RecientesAsync(ApplicationDbContext contexto, string usuarioId, int cantidad = MaximoEnLista)
        {
            return contexto.Notificaciones
                .AsNoTracking()
                .Where(n => n.UsuarioId == usuarioId)
                .OrderByDescending(n => n.Fecha)
                .ThenByDescending(n => n.Id)
                .Take(cantidad)
                .ToListAsync();
        }

        // Texto corto de cuándo llegó el aviso (ej. "hace 5 min")
        public static string Hace(DateTime fecha)
        {
            var transcurrido = DateTime.Now - fecha;

            if (transcurrido.TotalMinutes < 1)
            {
                return "hace un momento";
            }

            if (transcurrido.TotalMinutes < 60)
            {
                return $"hace {(int)transcurrido.TotalMinutes} min";
            }

            if (transcurrido.TotalHours < 24)
            {
                return $"hace {(int)transcurrido.TotalHours} h";
            }

            if (transcurrido.TotalDays < 7)
            {
                var dias = (int)transcurrido.TotalDays;
                return dias == 1 ? "hace 1 día" : $"hace {dias} días";
            }

            return fecha.ToString("dd/MM/yyyy");
        }

        // Solo se aceptan direcciones dentro del sitio (empiezan con una sola "/")
        public static bool EsUrlLocal(string? url)
        {
            return !string.IsNullOrEmpty(url)
                && url.StartsWith('/')
                && !url.StartsWith("//")
                && !url.StartsWith("/\\");
        }

        private static Notificacion Crear(string usuarioId, string titulo, string mensaje, string? url, string icono)
        {
            return new Notificacion
            {
                UsuarioId = usuarioId,
                Titulo = Recortar(titulo, LargoTitulo),
                Mensaje = Recortar(mensaje, LargoMensaje),
                Url = EsUrlLocal(url) ? Recortar(url!, LargoUrl) : null,
                Icono = string.IsNullOrWhiteSpace(icono) ? "bi-bell" : icono,
                Fecha = DateTime.Now,
                Leida = false
            };
        }

        private static string Recortar(string texto, int largo)
        {
            texto = texto.Trim();
            return texto.Length <= largo ? texto : texto[..(largo - 1)] + "…";
        }
    }
}
