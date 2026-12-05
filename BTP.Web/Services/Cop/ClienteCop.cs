using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.Extensions.Options;

namespace BTP.Web.Services
{
    // Resultado de una llamada a COP. "Error" es una descripción general, nunca datos de la entrevista.
    public record ResultadoCop(bool Exito, string? Error)
    {
        public static ResultadoCop Bien() => new(true, null);

        public static ResultadoCop Fallo(string error) => new(false, error);
    }

    // Llama al backend de COP con la clave de integración.
    //   Crear o actualizar:  PUT    {UrlBase}/integracion/btp/entrevistas/{idEntrevista}
    //   Borrar:              DELETE {UrlBase}/integracion/btp/entrevistas/{idEntrevista}
    // Encabezado en cada petición: X-Clave-Integracion: {Cop:ClaveIntegracion}
    public class ClienteCop
    {
        public const string EncabezadoClave = "X-Clave-Integracion";

        // camelCase y acentos tal cual ("En línea")
        public static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        private readonly HttpClient _http;
        private readonly OpcionesCop _opciones;

        public ClienteCop(HttpClient http, IOptions<OpcionesCop> opciones)
        {
            _http = http;
            _opciones = opciones.Value;
            _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(_opciones.SegundosEspera, 5, 120));
        }

        public bool EstaConfigurado => _opciones.EstaConfigurada;

        public string UrlPublicaBtp => _opciones.UrlPublicaBtp;

        // PUT: crea o actualiza la entrevista en COP
        public async Task<ResultadoCop> GuardarAsync(int entrevistaId, DatosEntrevistaCop datos, CancellationToken cancelacion = default)
        {
            using var solicitud = new HttpRequestMessage(HttpMethod.Put, Direccion(entrevistaId))
            {
                Content = JsonContent.Create(datos, options: OpcionesJson)
            };

            return await EnviarAsync(solicitud, borrando: false, cancelacion);
        }

        // DELETE: borra la entrevista de COP
        public async Task<ResultadoCop> BorrarAsync(int entrevistaId, CancellationToken cancelacion = default)
        {
            using var solicitud = new HttpRequestMessage(HttpMethod.Delete, Direccion(entrevistaId));

            return await EnviarAsync(solicitud, borrando: true, cancelacion);
        }

        public string Direccion(int entrevistaId)
        {
            return $"{_opciones.UrlBase.TrimEnd('/')}/integracion/btp/entrevistas/{entrevistaId}";
        }

        private async Task<ResultadoCop> EnviarAsync(HttpRequestMessage solicitud, bool borrando, CancellationToken cancelacion)
        {
            if (!_opciones.EstaConfigurada)
            {
                return ResultadoCop.Fallo("La integración con COP no está configurada (falta UrlBase o ClaveIntegracion).");
            }

            solicitud.Headers.Add(EncabezadoClave, _opciones.ClaveIntegracion);
            solicitud.Headers.Add("Accept", "application/json");

            try
            {
                using var respuesta = await _http.SendAsync(solicitud, cancelacion);

                if (respuesta.IsSuccessStatusCode)
                {
                    return ResultadoCop.Bien();
                }

                // Borrar algo que COP ya no tiene cuenta como hecho
                if (borrando && respuesta.StatusCode == HttpStatusCode.NotFound)
                {
                    return ResultadoCop.Bien();
                }

                return ResultadoCop.Fallo(DescribirCodigo(respuesta.StatusCode));
            }
            catch (TaskCanceledException) when (!cancelacion.IsCancellationRequested)
            {
                return ResultadoCop.Fallo("COP no respondió a tiempo (puede estar despertando en Render).");
            }
            catch (HttpRequestException)
            {
                return ResultadoCop.Fallo("No se pudo conectar con COP.");
            }
        }

        // Descripción general del código de respuesta (sin el cuerpo, que podría traer datos personales)
        public static string DescribirCodigo(HttpStatusCode codigo)
        {
            var numero = (int)codigo;

            return codigo switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    $"COP rechazó la clave de integración (HTTP {numero}).",
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
                    $"COP rechazó los datos enviados (HTTP {numero}).",
                HttpStatusCode.NotFound =>
                    $"COP no encontró la ruta de integración (HTTP {numero}).",
                _ when numero >= 500 =>
                    $"COP tuvo un error interno o está despertando (HTTP {numero}).",
                _ =>
                    $"COP respondió HTTP {numero}."
            };
        }
    }
}
