using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace BTP.Web.Services
{
    // Modo prueba: cuando el correo no está configurado, cada mensaje se guarda como HTML
    // en ArchivosPrivados/correos para poder abrirlo en el navegador.
    // Lo usan el servicio de Brevo y el de SMTP.
    public static class CopiaCorreo
    {
        public static string Carpeta(IWebHostEnvironment entorno)
        {
            return Path.Combine(entorno.ContentRootPath, "ArchivosPrivados", "correos");
        }

        public static async Task<bool> GuardarAsync(
            string carpeta,
            string destinatario,
            string asunto,
            string cuerpoHtml,
            ILogger logger)
        {
            try
            {
                Directory.CreateDirectory(carpeta);

                var nombreSeguro = Regex.Replace(asunto, @"[^a-zA-Z0-9áéíóúñÁÉÍÓÚÑ]+", "-").Trim('-');
                if (nombreSeguro.Length > 50)
                {
                    nombreSeguro = nombreSeguro[..50];
                }

                var archivo = Path.Combine(carpeta, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}_{nombreSeguro}.html");
                var encabezado = $"<!-- Para: {WebUtility.HtmlEncode(destinatario)} | Asunto: {WebUtility.HtmlEncode(asunto)} -->\n";

                await File.WriteAllTextAsync(archivo, encabezado + cuerpoHtml, Encoding.UTF8);

                logger.LogWarning(
                    "Correo NO enviado (servicio sin configurar). Copia guardada en {Archivo}. Para: {Destinatario}",
                    archivo, destinatario);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "No se pudo guardar la copia del correo para {Destinatario}", destinatario);
                return false;
            }
        }
    }
}
