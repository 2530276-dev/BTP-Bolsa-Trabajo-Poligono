using System.Web;
using Npgsql;

namespace BTP.Web.Helpers
{
    // Neon y Render entregan la base de datos como dirección:
    //   postgresql://usuario:clave@servidor/base?sslmode=require
    // Npgsql necesita el formato "Host=...;Database=...;Username=...".
    // Esta clase acepta los dos para que se pueda pegar la cadena tal como la da Neon.
    public static class CadenaConexion
    {
        public static string Normalizar(string cadena)
        {
            var limpia = cadena.Trim();

            var esDireccion = limpia.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                || limpia.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

            if (!esDireccion)
            {
                return limpia;
            }

            var direccion = new Uri(limpia);
            var credenciales = direccion.UserInfo.Split(':', 2);
            var parametros = HttpUtility.ParseQueryString(direccion.Query);

            var constructor = new NpgsqlConnectionStringBuilder
            {
                Host = direccion.Host,
                Port = direccion.Port > 0 ? direccion.Port : 5432,
                Database = Uri.UnescapeDataString(direccion.AbsolutePath.TrimStart('/')),
                Username = Uri.UnescapeDataString(credenciales[0]),
                Password = credenciales.Length > 1 ? Uri.UnescapeDataString(credenciales[1]) : null,

                // Neon exige conexión cifrada; solo se desactiva si la dirección lo pide
                SslMode = string.Equals(parametros["sslmode"], "disable", StringComparison.OrdinalIgnoreCase)
                    ? SslMode.Disable
                    : SslMode.Require
            };

            return constructor.ConnectionString;
        }
    }
}
