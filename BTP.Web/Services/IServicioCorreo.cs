namespace BTP.Web.Services
{
    public interface IServicioCorreo
    {
        // Envía un correo en HTML. Devuelve false si no se pudo enviar (el error queda en el log).
        Task<bool> EnviarAsync(string destinatario, string asunto, string cuerpoHtml);
    }
}
