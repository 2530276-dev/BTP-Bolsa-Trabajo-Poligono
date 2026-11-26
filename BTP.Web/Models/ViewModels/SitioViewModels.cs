using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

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

        [Display(Name = "Categoría")]
        public int? CategoriaId { get; set; }

        [Display(Name = "Modalidad")]
        public Modalidad? Modalidad { get; set; }

        [Display(Name = "Jornada")]
        public TipoJornada? Jornada { get; set; }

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
        public bool Bloqueado { get; set; }
    }
}
