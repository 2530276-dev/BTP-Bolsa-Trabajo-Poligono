namespace BTP.Web.Models
{
    // BTP-RN-05: taller del catálogo que cursó un participante (relación varios a varios)
    public class TallerCursado
    {
        public int Id { get; set; }

        public int CandidatoId { get; set; }

        public Candidato? Candidato { get; set; }

        public int CategoriaId { get; set; }

        public Categoria? Categoria { get; set; }
    }
}
