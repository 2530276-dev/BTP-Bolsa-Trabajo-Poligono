using System.Net;
using System.Text.Json;
using BTP.Tests.Apoyo;
using BTP.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BTP.Tests.Unitarias
{
    // Servicio de correo con la API de Brevo (sin conectarse a internet)
    public class CorreoBrevoTests : IDisposable
    {
        private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "btp-brevo-" + Guid.NewGuid().ToString("N"));

        // Responde como lo haría Brevo y guarda la última solicitud para revisarla
        private class BrevoFalso : HttpMessageHandler
        {
            private readonly HttpStatusCode _codigo;

            public BrevoFalso(HttpStatusCode codigo)
            {
                _codigo = codigo;
            }

            public HttpRequestMessage? Solicitud { get; private set; }

            public string Cuerpo { get; private set; } = string.Empty;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Solicitud = request;
                Cuerpo = request.Content == null
                    ? string.Empty
                    : await request.Content.ReadAsStringAsync(cancellationToken);

                return new HttpResponseMessage(_codigo)
                {
                    Content = new StringContent("{\"messageId\":\"<prueba@brevo>\"}")
                };
            }
        }

        private static OpcionesCorreo Configurado() => new()
        {
            Habilitado = true,
            Proveedor = "Brevo",
            ApiKey = "xkeysib-prueba",
            Remitente = "centro@correo.mx",
            NombreRemitente = "BTP"
        };

        private ServicioCorreoBrevo Crear(OpcionesCorreo opciones, HttpMessageHandler manejador)
        {
            Directory.CreateDirectory(_carpeta);

            return new ServicioCorreoBrevo(
                new HttpClient(manejador),
                Options.Create(opciones),
                NullLogger<ServicioCorreoBrevo>.Instance,
                new EntornoFalso(_carpeta));
        }

        private string[] CorreosGuardados()
        {
            var carpeta = Path.Combine(_carpeta, "ArchivosPrivados", "correos");
            return Directory.Exists(carpeta) ? Directory.GetFiles(carpeta) : Array.Empty<string>();
        }

        [Fact]
        public async Task Configurado_EnviaALaApiDeBrevoConLaClave()
        {
            var brevo = new BrevoFalso(HttpStatusCode.Created);
            var servicio = Crear(Configurado(), brevo);

            var enviado = await servicio.EnviarAsync("rosa@correo.mx", "Prueba BTP", "<p>Hola</p>");

            Assert.True(enviado);
            Assert.NotNull(brevo.Solicitud);
            Assert.Equal(HttpMethod.Post, brevo.Solicitud!.Method);
            Assert.Equal(ServicioCorreoBrevo.DireccionApi, brevo.Solicitud.RequestUri!.ToString());
            Assert.Equal("xkeysib-prueba", brevo.Solicitud.Headers.GetValues("api-key").Single());

            using var json = JsonDocument.Parse(brevo.Cuerpo);
            var raiz = json.RootElement;
            Assert.Equal("centro@correo.mx", raiz.GetProperty("sender").GetProperty("email").GetString());
            Assert.Equal("rosa@correo.mx", raiz.GetProperty("to")[0].GetProperty("email").GetString());
            Assert.Equal("Prueba BTP", raiz.GetProperty("subject").GetString());
            Assert.Equal("<p>Hola</p>", raiz.GetProperty("htmlContent").GetString());

            Assert.Empty(CorreosGuardados());
        }

        [Fact]
        public async Task BrevoRechaza_DevuelveFalsoSinRomperLaApp()
        {
            var servicio = Crear(Configurado(), new BrevoFalso(HttpStatusCode.Unauthorized));

            var enviado = await servicio.EnviarAsync("rosa@correo.mx", "Prueba", "<p>Hola</p>");

            Assert.False(enviado);
        }

        [Fact]
        public async Task SinClave_GuardaUnaCopiaYNoLlamaABrevo()
        {
            var brevo = new BrevoFalso(HttpStatusCode.Created);
            var opciones = Configurado();
            opciones.ApiKey = "";
            var servicio = Crear(opciones, brevo);

            var enviado = await servicio.EnviarAsync("rosa@correo.mx", "Prueba BTP", "<p>Hola</p>");

            Assert.True(enviado);
            Assert.Null(brevo.Solicitud);
            Assert.Single(CorreosGuardados());
        }

        [Fact]
        public async Task SinRemitente_GuardaUnaCopiaYNoLlamaABrevo()
        {
            var brevo = new BrevoFalso(HttpStatusCode.Created);
            var opciones = Configurado();
            opciones.Remitente = "";
            var servicio = Crear(opciones, brevo);

            await servicio.EnviarAsync("rosa@correo.mx", "Prueba BTP", "<p>Hola</p>");

            Assert.Null(brevo.Solicitud);
            Assert.Single(CorreosGuardados());
        }

        [Fact]
        public async Task SinDestinatario_NoEnviaNada()
        {
            var brevo = new BrevoFalso(HttpStatusCode.Created);
            var servicio = Crear(Configurado(), brevo);

            var enviado = await servicio.EnviarAsync("", "Prueba", "<p>Hola</p>");

            Assert.False(enviado);
            Assert.Null(brevo.Solicitud);
        }

        public void Dispose()
        {
            if (Directory.Exists(_carpeta))
            {
                Directory.Delete(_carpeta, recursive: true);
            }
        }
    }
}
