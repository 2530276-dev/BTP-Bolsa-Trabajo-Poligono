namespace BTP.Web.Services
{
    // Configuración del servicio de correo (sección "Correo" de appsettings / user-secrets)
    public class OpcionesCorreo
    {
        // false = los correos se guardan como archivo HTML en ArchivosPrivados/correos (modo prueba)
        public bool Habilitado { get; set; }

        // Mailtrap: sandbox.smtp.mailtrap.io / 2525   ·   Gmail: smtp.gmail.com / 587
        public string Servidor { get; set; } = "sandbox.smtp.mailtrap.io";

        public int Puerto { get; set; } = 2525;

        public bool UsarSsl { get; set; } = true;

        // Mailtrap: "Username" de la pestaña Integration · Gmail: tu cuenta de Gmail
        public string Usuario { get; set; } = string.Empty;

        // Mailtrap: "Password" de la pestaña Integration · Gmail: contraseña de aplicación
        public string Password { get; set; } = string.Empty;

        // Dirección que aparece como remitente
        public string? Remitente { get; set; } = "notificaciones@btp.mx";

        public string NombreRemitente { get; set; } = "BTP · Bolsa de Trabajo Polígono";
    }
}
