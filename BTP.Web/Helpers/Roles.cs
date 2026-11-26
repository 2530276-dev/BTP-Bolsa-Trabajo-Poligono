namespace BTP.Web.Helpers
{
    // Nombres de los roles del sistema (se usan en [Authorize(Roles = ...)])
    public static class Roles
    {
        public const string Administrador = "Administrador";
        public const string Empresa = "Empresa";
        public const string Candidato = "Candidato";

        public static readonly string[] Todos = { Administrador, Empresa, Candidato };
    }
}
