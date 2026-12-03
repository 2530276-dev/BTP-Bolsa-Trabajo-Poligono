namespace BTP.Web.Services
{
    // Configuración del servicio de correo (sección "Correo" de appsettings / user-secrets / Render)
    public class OpcionesCorreo
    {
        // false = los correos se guardan como archivo HTML en ArchivosPrivados/correos (modo prueba)
        public bool Habilitado { get; set; }

        // "Brevo" = API de Brevo por HTTPS (funciona en Render gratis)
        // "Smtp"  = servidor SMTP (Gmail u otro; en Render gratis los puertos de SMTP están bloqueados)
        public string Proveedor { get; set; } = "Brevo";

        // ---- Brevo ----

        // Clave de la API de Brevo (empieza con "xkeysib-"): SMTP & API → API Keys
        public string ApiKey { get; set; } = string.Empty;

        // ---- SMTP ----

        // Gmail: smtp.gmail.com / 587
        public string Servidor { get; set; } = "smtp.gmail.com";

        public int Puerto { get; set; } = 587;

        public bool UsarSsl { get; set; } = true;

        // Gmail: tu cuenta de Gmail
        public string Usuario { get; set; } = string.Empty;

        // Gmail: contraseña de aplicación
        public string Password { get; set; } = string.Empty;

        // ---- Ambos ----

        // Dirección que aparece como remitente.
        // En Brevo debe ser un remitente verificado (Senders, domains & dedicated IPs → Senders).
        public string? Remitente { get; set; }

        public string NombreRemitente { get; set; } = "BTP · Bolsa de Trabajo Polígono";

        public bool UsaBrevo => string.Equals(Proveedor, "Brevo", StringComparison.OrdinalIgnoreCase);
    }
}
