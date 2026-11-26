using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace BTP.Web.Services
{
    // Envía correos por SMTP: Mailtrap (pruebas, como en la guía de la materia) o Gmail (correos reales).
    // Si el correo no está habilitado, guarda cada mensaje como HTML para revisarlo.
    public class ServicioCorreoSmtp : IServicioCorreo
    {
        private readonly OpcionesCorreo _opciones;
        private readonly ILogger<ServicioCorreoSmtp> _logger;
        private readonly string _carpetaPrueba;

        public ServicioCorreoSmtp(IOptions<OpcionesCorreo> opciones, ILogger<ServicioCorreoSmtp> logger, IWebHostEnvironment entorno)
        {
            _opciones = opciones.Value;
            _logger = logger;
            _carpetaPrueba = Path.Combine(entorno.ContentRootPath, "ArchivosPrivados", "correos");
        }

        public async Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            if (string.IsNullOrWhiteSpace(destinatario))
            {
                return false;
            }

            if (!_opciones.Habilitado || string.IsNullOrWhiteSpace(_opciones.Usuario))
            {
                return await GuardarCopiaAsync(destinatario, asunto, cuerpoHtml);
            }

            try
            {
                // En Mailtrap el usuario no es un correo, por eso se usa "Remitente"
                var remitente = !string.IsNullOrWhiteSpace(_opciones.Remitente)
                    ? _opciones.Remitente
                    : _opciones.Usuario.Contains('@') ? _opciones.Usuario : "notificaciones@btp.mx";

                using var mensaje = new MailMessage
                {
                    From = new MailAddress(remitente, _opciones.NombreRemitente),
                    Subject = asunto,
                    Body = cuerpoHtml,
                    IsBodyHtml = true,
                    BodyEncoding = Encoding.UTF8,
                    SubjectEncoding = Encoding.UTF8
                };

                mensaje.To.Add(destinatario);

                using var cliente = new SmtpClient(_opciones.Servidor, _opciones.Puerto)
                {
                    EnableSsl = _opciones.UsarSsl,
                    Credentials = new NetworkCredential(_opciones.Usuario, _opciones.Password),
                    Timeout = 15000
                };

                await cliente.SendMailAsync(mensaje);

                _logger.LogInformation("Correo enviado a {Destinatario}: {Asunto}", destinatario, asunto);
                return true;
            }
            catch (Exception ex)
            {
                // Un error de correo no debe detener la acción del usuario
                _logger.LogError(ex, "No se pudo enviar el correo a {Destinatario}: {Asunto}", destinatario, asunto);
                return false;
            }
        }

        // Modo prueba: guarda el correo en ArchivosPrivados/correos para poder abrirlo en el navegador
        private async Task<bool> GuardarCopiaAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            try
            {
                Directory.CreateDirectory(_carpetaPrueba);

                var nombreSeguro = Regex.Replace(asunto, @"[^a-zA-Z0-9áéíóúñÁÉÍÓÚÑ]+", "-").Trim('-');
                if (nombreSeguro.Length > 50)
                {
                    nombreSeguro = nombreSeguro[..50];
                }

                var archivo = Path.Combine(_carpetaPrueba, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}_{nombreSeguro}.html");
                var encabezado = $"<!-- Para: {WebUtility.HtmlEncode(destinatario)} | Asunto: {WebUtility.HtmlEncode(asunto)} -->\n";

                await File.WriteAllTextAsync(archivo, encabezado + cuerpoHtml, Encoding.UTF8);

                _logger.LogWarning(
                    "Correo NO enviado (servicio deshabilitado). Copia guardada en {Archivo}. Para: {Destinatario}",
                    archivo, destinatario);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo guardar la copia del correo para {Destinatario}", destinatario);
                return false;
            }
        }
    }
}
