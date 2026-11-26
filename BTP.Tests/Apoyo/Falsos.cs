using BTP.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.FileProviders;

namespace BTP.Tests.Apoyo
{
    // Servicio de correo falso: no envía nada, solo guarda lo que se "envió"
    public class CorreoFalso : IServicioCorreo
    {
        public List<(string Para, string Asunto, string Html)> Enviados { get; } = new();

        public Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            Enviados.Add((destinatario, asunto, cuerpoHtml));
            return Task.FromResult(true);
        }
    }

    // Entorno web falso con una carpeta temporal como raíz del proyecto
    public class EntornoFalso : IWebHostEnvironment
    {
        public EntornoFalso(string carpeta)
        {
            ContentRootPath = carpeta;
            WebRootPath = carpeta;
        }

        public string WebRootPath { get; set; }
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "BTP.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
    }

    // Generador de URLs falso para los Url.Action(...) de los controladores
    public class UrlFalsa : IUrlHelper
    {
        public ActionContext ActionContext { get; } = new ActionContext();

        public string? Action(UrlActionContext contexto) =>
            $"http://localhost/{contexto.Controller}/{contexto.Action}";

        public string? Content(string? contentPath) => contentPath;

        public bool IsLocalUrl(string? url) => url != null && url.StartsWith('/');

        public string? Link(string? routeName, object? values) => "http://localhost/";

        public string? RouteUrl(UrlRouteContext routeContext) => "http://localhost/";
    }

    // TempData sin almacenamiento real
    public class TempDataFalso : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
