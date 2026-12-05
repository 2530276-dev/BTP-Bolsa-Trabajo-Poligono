using System.Net;
using BTP.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BTP.Tests.Apoyo
{
    // Simula el backend de COP: guarda cada petición que recibe y responde con el código indicado
    public class CopFalso : HttpMessageHandler
    {
        public const string UrlBase = "https://cop.prueba";
        public const string Clave = "clave-de-prueba";
        public const string UrlPublicaBtp = "https://btp.prueba";

        public record Peticion(HttpMethod Metodo, string Url, string? Clave, string Cuerpo);

        public List<Peticion> Recibidas { get; } = new();

        // Código con el que responde COP (se puede cambiar a mitad de la prueba)
        public HttpStatusCode Respuesta { get; set; } = HttpStatusCode.OK;

        // true = simula que COP no contesta (dormido)
        public bool SinConexion { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (SinConexion)
            {
                throw new HttpRequestException("Sin conexión (prueba)");
            }

            var cuerpo = request.Content == null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            var clave = request.Headers.TryGetValues(ClienteCop.EncabezadoClave, out var valores)
                ? valores.FirstOrDefault()
                : null;

            Recibidas.Add(new Peticion(request.Method, request.RequestUri!.ToString(), clave, cuerpo));

            return new HttpResponseMessage(Respuesta);
        }

        // Procesador de la cola conectado a este COP falso
        public ProcesadorEnviosCop Procesador(BTP.Web.Data.ApplicationDbContext contexto)
        {
            var opciones = Options.Create(new OpcionesCop
            {
                UrlBase = UrlBase,
                ClaveIntegracion = Clave,
                UrlPublicaBtp = UrlPublicaBtp
            });

            var cliente = new ClienteCop(new HttpClient(this), opciones);

            return new ProcesadorEnviosCop(contexto, cliente, NullLogger<ProcesadorEnviosCop>.Instance);
        }
    }
}
