namespace BTP.Web.Models.ViewModels
{
    // Datos de la campanita del encabezado y de la página "Notificaciones"
    public class CampanitaViewModel
    {
        public int NoLeidas { get; set; }

        public List<Notificacion> Recientes { get; set; } = new();

        // Texto del contador (a partir de 100 se muestra "99+")
        public string TextoContador => NoLeidas > 99 ? "99+" : NoLeidas.ToString();
    }
}
