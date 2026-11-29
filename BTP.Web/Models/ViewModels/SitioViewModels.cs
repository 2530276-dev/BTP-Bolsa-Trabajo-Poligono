using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BTP.Web.Models.ViewModels
{
    public class InicioViewModel
    {
        public int VacantesActivas { get; set; }
        public int EmpresasAprobadas { get; set; }
        public int Candidatos { get; set; }
        public int Contrataciones { get; set; }
        public List<Vacante> UltimasVacantes { get; set; } = new();
        public List<CategoriaConteo> Categorias { get; set; } = new();
    }

    public class CategoriaConteo
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Icono { get; set; } = string.Empty;
        public int Total { get; set; }
    }

    public class BuscarVacantesViewModel
    {
        [Display(Name = "Puesto o palabra clave")]
        public string? Q { get; set; }

        [Display(Name = "Taller")]
        public int? CategoriaId { get; set; }

        [Display(Name = "Modalidad")]
        public Modalidad? Modalidad { get; set; }

        [Display(Name = "Jornada")]
        public TipoJornada? Jornada { get; set; }

        // BTP-RN-10: filtros nuevos
        [Display(Name = "Tipo de puesto")]
        public TipoPuesto? TipoPuesto { get; set; }

        [Display(Name = "Horario")]
        public Horario? Horario { get; set; }

        public int Pagina { get; set; } = 1;
        public int TotalPaginas { get; set; }
        public int TotalResultados { get; set; }

        public List<Vacante> Resultados { get; set; } = new();
    }

    public class DetalleVacanteViewModel
    {
        public Vacante Vacante { get; set; } = null!;
        public bool EsCandidato { get; set; }
        public bool TienePerfil { get; set; }
        public Postulacion? MiPostulacion { get; set; }
        public bool EsDuenia { get; set; }
        public int TotalPostulaciones { get; set; }

        [StringLength(1000, ErrorMessage = "Máximo {1} caracteres.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Mensaje para la empresa (opcional)")]
        public string? Mensaje { get; set; }
    }

    public class PerfilCandidatoViewModel
    {
        public Candidato Candidato { get; set; } = new();

        [Display(Name = "Currículum en PDF (máx. 2 MB)")]
        public IFormFile? ArchivoCv { get; set; }

        // BTP-RN-05: talleres del catálogo que cursó (varios)
        [Display(Name = "Talleres que cursaste en el Centro")]
        public List<int> TalleresSeleccionados { get; set; } = new();

        // BTP-RN-05: franjas de horario (varias)
        [Display(Name = "Disponibilidad de horario")]
        public List<Horario> HorariosSeleccionados { get; set; } = new();

        // Catálogo para dibujar las casillas (no viene del formulario)
        [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
        public List<Categoria> TalleresDisponibles { get; set; } = new();
    }

    // BTP-RN-06 / BTP-RN-07: pantalla "Constancias y portafolio" del participante
    public class DocumentosViewModel
    {
        public Candidato Candidato { get; set; } = null!;
        public List<Constancia> Constancias { get; set; } = new();
        public List<FotoPortafolio> Fotos { get; set; } = new();
        public List<Categoria> Talleres { get; set; } = new();
        public SubirConstanciaViewModel NuevaConstancia { get; set; } = new();
        public SubirFotoViewModel NuevaFoto { get; set; } = new();
    }

    // BTP-RN-06
    public class SubirConstanciaViewModel
    {
        [Required(ErrorMessage = "Elige el taller al que pertenece la constancia.")]
        [Display(Name = "Taller")]
        public int? CategoriaId { get; set; }

        [Display(Name = "Constancia (PDF, JPG o PNG, máx. 2 MB)")]
        public IFormFile? Archivo { get; set; }
    }

    // BTP-RN-07
    public class SubirFotoViewModel
    {
        [Required(ErrorMessage = "Escribe una descripción corta de la foto.")]
        [StringLength(150, ErrorMessage = "Máximo {1} caracteres.")]
        [RegularExpression(BTP.Web.Helpers.Comodines.Alfanumerico, ErrorMessage = BTP.Web.Helpers.Comodines.MensajeAlfanumerico)]
        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [Display(Name = "Foto (JPG o PNG, máx. 3 MB)")]
        public IFormFile? Archivo { get; set; }
    }

    public class CambiarEstatusViewModel
    {
        public int PostulacionId { get; set; }

        [Display(Name = "Nuevo estatus")]
        public EstatusPostulacion Estatus { get; set; }

        [StringLength(500, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Comentarios para el candidato")]
        public string? NotasEmpresa { get; set; }
    }

    public class RechazoViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Escribe el motivo.")]
        [StringLength(300, ErrorMessage = "Máximo {1} caracteres.")]
        [Display(Name = "Motivo")]
        public string Motivo { get; set; } = string.Empty;
    }

    public class PanelViewModel
    {
        public int EmpresasPendientes { get; set; }
        public int EmpresasAprobadas { get; set; }
        public int VacantesEnRevision { get; set; }
        public int VacantesPublicadas { get; set; }
        public int Candidatos { get; set; }
        public int Postulaciones { get; set; }
        public int Contrataciones { get; set; }
        public List<CategoriaConteo> PostulacionesPorCategoria { get; set; } = new();
        public Dictionary<EstatusPostulacion, int> PostulacionesPorEstatus { get; set; } = new();
        public List<Empresa> UltimasEmpresasPendientes { get; set; } = new();
        public List<Vacante> UltimasVacantesEnRevision { get; set; } = new();
    }

    public class UsuarioListadoViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; }

        // BTP-RN-19: suspendida por el Centro (con motivo) o bloqueada un rato por intentos fallidos
        public bool Suspendido { get; set; }
        public string? MotivoSuspension { get; set; }
        public bool BloqueoTemporal { get; set; }

        // BTP-RN-20: perfil de participante retirado
        public int? CandidatoId { get; set; }
        public bool PerfilRetirado { get; set; }
        public string? MotivoRetiro { get; set; }
    }

    // BTP-RN-19 / BTP-RN-20: suspender una cuenta o retirar un perfil siempre lleva motivo
    public class ModeracionViewModel
    {
        public string Id { get; set; } = string.Empty;

        [ValidateNever]
        public string NombreCompleto { get; set; } = string.Empty;

        [ValidateNever]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el motivo. La persona verá este texto.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre {2} y {1} caracteres.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Motivo general")]
        public string Motivo { get; set; } = string.Empty;
    }
}
