using System.ComponentModel.DataAnnotations;

namespace BTP.Web.Models.ViewModels
{
    // BTP-RN-13: filtros del buscador de participantes (para negocios aprobados)
    public class BuscarParticipantesViewModel
    {
        [Display(Name = "Taller cursado")]
        public int? TallerId { get; set; }

        [Display(Name = "Habilidad")]
        [StringLength(60)]
        public string? Habilidad { get; set; }

        [Display(Name = "Disponibilidad")]
        public Horario? Horario { get; set; }

        public int Pagina { get; set; } = 1;
        public int TotalPaginas { get; set; }
        public int TotalResultados { get; set; }

        public List<ParticipanteResumen> Resultados { get; set; } = new();
    }

    // Tarjeta de un participante en los resultados
    public class ParticipanteResumen
    {
        public int Id { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string Colonia { get; set; } = string.Empty;
        public string? Habilidades { get; set; }
        public Horario Disponibilidad { get; set; }
        public List<string> Talleres { get; set; } = new();
        public int ConstanciasVerificadas { get; set; }
        public int Fotos { get; set; }
    }

    // BTP-RN-14 / BTP-RN-15: perfil completo que ve el negocio
    public class PerfilParticipanteViewModel
    {
        public Candidato Candidato { get; set; } = null!;
        public List<Categoria> Talleres { get; set; } = new();
        public List<Constancia> ConstanciasVerificadas { get; set; } = new();
        public List<FotoPortafolio> Fotos { get; set; } = new();

        // BTP-RI-06: solo lo que el participante autorizó (null = no autorizado)
        public string? Telefono { get; set; }
        public string? Correo { get; set; }

        // El CV sigue su regla: solo si se postuló a una vacante de este negocio
        public bool PuedeVerCv { get; set; }

        public ContactarParticipanteViewModel Contacto { get; set; } = new();
    }

    // BTP-RN-15: mensaje del negocio al participante (se envía por correo sin revelar el correo del participante)
    public class ContactarParticipanteViewModel
    {
        public int CandidatoId { get; set; }

        [Required(ErrorMessage = "Escribe tu mensaje.")]
        [StringLength(1000, MinimumLength = 20, ErrorMessage = "El mensaje debe tener entre {2} y {1} caracteres.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Mensaje para el participante")]
        public string Mensaje { get; set; } = string.Empty;
    }
}
