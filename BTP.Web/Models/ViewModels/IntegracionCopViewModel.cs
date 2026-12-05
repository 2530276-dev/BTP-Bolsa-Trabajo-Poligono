namespace BTP.Web.Models.ViewModels
{
    // Admin > Integración con COP: solo conteos y errores, nunca datos de las entrevistas
    public class IntegracionCopViewModel
    {
        public bool Configurada { get; set; }

        // Solo dice si hay clave; la clave nunca se muestra
        public bool ClaveConfigurada { get; set; }

        // Clave con la que COP pide confirmaciones a BTP (tampoco se muestra)
        public bool ClaveRetornoConfigurada { get; set; }

        // Cuántas entrevistas confirmó el candidato desde la app COP
        public int ConfirmacionesDesdeCop { get; set; }

        public string UrlBase { get; set; } = string.Empty;

        public string UrlPublicaBtp { get; set; } = string.Empty;

        public int Pendientes { get; set; }

        public int ListosParaEnviar { get; set; }

        public int ConReintentos { get; set; }

        public int Abandonados { get; set; }

        public string? UltimoError { get; set; }

        public DateTime? FechaUltimoError { get; set; }

        public int CandidatosQueComparten { get; set; }
    }
}
