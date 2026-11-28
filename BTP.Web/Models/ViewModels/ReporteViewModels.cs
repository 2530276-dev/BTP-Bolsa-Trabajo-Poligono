namespace BTP.Web.Models.ViewModels
{
    // Reporte de lo que pasó en la bolsa de trabajo durante un mes
    public class ReporteMensualViewModel
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string NombreMes { get; set; } = string.Empty;

        public IndicadoresMes Actual { get; set; } = new();
        public IndicadoresMes Anterior { get; set; } = new();

        // Postulaciones recibidas cada día del mes (índice 0 = día 1)
        public List<int> PostulacionesPorDia { get; set; } = new();

        public List<CategoriaConteo> PostulacionesPorCategoria { get; set; } = new();
        public List<VacanteSolicitada> VacantesMasSolicitadas { get; set; } = new();
        public List<EventoActividad> Actividad { get; set; } = new();
    }

    public class IndicadoresMes
    {
        public int UsuariosNuevos { get; set; }
        public int CandidatosNuevos { get; set; }
        public int EmpresasNuevas { get; set; }
        public int VacantesPublicadas { get; set; }
        public int Postulaciones { get; set; }
        public int Contrataciones { get; set; }

        // Porcentaje de postulaciones del mes que terminaron en contratación
        public int TasaContratacion => Postulaciones == 0 ? 0 : (int)Math.Round(Contrataciones * 100.0 / Postulaciones);
    }

    public class VacanteSolicitada
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public int Postulaciones { get; set; }
    }

    public class EventoActividad
    {
        public DateTime Fecha { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Icono { get; set; } = "bi-dot";
        public string Descripcion { get; set; } = string.Empty;

        // Dirección del panel para ver el detalle (opcional)
        public string? Controlador { get; set; }
        public int? Id { get; set; }
    }
}
