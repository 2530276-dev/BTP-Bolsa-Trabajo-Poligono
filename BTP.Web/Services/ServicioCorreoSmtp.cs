using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;

namespace BTP.Web.Services
{
    // Envía correos por SMTP (por ejemplo Gmail). Se usa con "Correo:Proveedor" = "Smtp".
    // En Render gratis los puertos de SMTP están bloqueados: ahí se usa ServicioCorreoBrevo.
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
            _carpetaPrueba = CopiaCorreo.Carpeta(entorno);
        }

        public async Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            if (string.IsNullOrWhiteSpace(destinatario))
            {
                return false;
            }

            if (!_opciones.Habilitado || string.IsNullOrWhiteSpace(_opciones.Usuario))
            {
                return await CopiaCorreo.GuardarAsync(_carpetaPrueba, destinatario, asunto, cuerpoHtml, _logger);
            }

            try
            {
                // Si no hay "Remitente", se usa la cuenta con la que se entra al servidor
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
    }
}
