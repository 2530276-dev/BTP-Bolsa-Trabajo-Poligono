using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace BTP.Web.Services
{
    // Envía correos reales con la API de Brevo (brevo.com, plan gratis de 300 correos al día).
    // Usa HTTPS (puerto 443), por eso funciona en Render gratis, que bloquea los puertos de SMTP.
    // Si falta la clave o el remitente, guarda cada mensaje como HTML para revisarlo (modo prueba).
    public class ServicioCorreoBrevo : IServicioCorreo
    {
        // Dirección de la API de Brevo para correos transaccionales
        public const string DireccionApi = "https://api.brevo.com/v3/smtp/email";

        private readonly HttpClient _http;
        private readonly OpcionesCorreo _opciones;
        private readonly ILogger<ServicioCorreoBrevo> _logger;
        private readonly string _carpetaPrueba;

        public ServicioCorreoBrevo(
            HttpClient http,
            IOptions<OpcionesCorreo> opciones,
            ILogger<ServicioCorreoBrevo> logger,
            IWebHostEnvironment entorno)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(15);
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

            var configurado = _opciones.Habilitado
                && !string.IsNullOrWhiteSpace(_opciones.ApiKey)
                && !string.IsNullOrWhiteSpace(_opciones.Remitente);

            if (!configurado)
            {
                return await CopiaCorreo.GuardarAsync(_carpetaPrueba, destinatario, asunto, cuerpoHtml, _logger);
            }

            try
            {
                // Cuerpo que pide Brevo: remitente, destinatarios, asunto y contenido HTML
                var mensaje = new
                {
                    sender = new
                    {
                        name = _opciones.NombreRemitente,
                        email = _opciones.Remitente
                    },
                    to = new[]
                    {
                        new { email = destinatario }
                    },
                    subject = asunto,
                    htmlContent = cuerpoHtml
                };

                using var solicitud = new HttpRequestMessage(HttpMethod.Post, DireccionApi)
                {
                    Content = JsonContent.Create(mensaje)
                };

                solicitud.Headers.Add("api-key", _opciones.ApiKey);
                solicitud.Headers.Add("accept", "application/json");

                using var respuesta = await _http.SendAsync(solicitud);

                if (!respuesta.IsSuccessStatusCode)
                {
                    // Brevo explica el motivo en el cuerpo (remitente sin verificar, IP no autorizada, clave inválida...)
                    var detalle = await respuesta.Content.ReadAsStringAsync();

                    _logger.LogError(
                        "Brevo rechazó el correo a {Destinatario} ({Codigo}): {Detalle}",
                        destinatario, (int)respuesta.StatusCode, detalle);

                    return false;
                }

                _logger.LogInformation("Correo enviado con Brevo a {Destinatario}: {Asunto}", destinatario, asunto);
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
