namespace BTP.Web.Services
{
    // Configuración de la integración con COP (sección "Cop" de appsettings.json).
    // La clave NUNCA va en appsettings.json ni en GitHub: va en user-secrets ("Cop:ClaveIntegracion")
    // o en la variable de entorno Cop__ClaveIntegracion de Render.
    public class OpcionesCop
    {
        // Dirección del backend de COP, sin "/" al final
        public string UrlBase { get; set; } = string.Empty;

        // Clave compartida con COP; se manda en el encabezado X-Clave-Integracion
        public string ClaveIntegracion { get; set; } = string.Empty;

        // Clave que COP manda a BTP para pedir confirmaciones (encabezado X-Clave-Retorno).
        // Es distinta de ClaveIntegracion: cada app solo puede hacer lo suyo. Va en user-secrets o en Cop__ClaveRetorno.
        public string ClaveRetorno { get; set; } = string.Empty;

        // Dirección pública de BTP, para armar el enlace "Ver en BTP" que muestra COP
        public string UrlPublicaBtp { get; set; } = string.Empty;

        // Enlaces para llevar a las personas de BTP a COP (página "App COP" y avisos)
        // App web de COP (la sirve el mismo backend de COP)
        public string UrlWebCop { get; set; } = string.Empty;

        // Descarga del APK de Android (publicado en GitHub Releases del repositorio de COP).
        // Si se deja vacío, el botón de descarga no se muestra.
        public string UrlApkCop { get; set; } = string.Empty;

        // Segundos que se espera la respuesta de COP en cada envío
        public int SegundosEspera { get; set; } = 30;

        public bool EstaConfigurada =>
            !string.IsNullOrWhiteSpace(UrlBase)
            && !string.IsNullOrWhiteSpace(ClaveIntegracion);
    }
}
