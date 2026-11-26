namespace BTP.Web.Helpers
{
    // Carpeta donde se guardan los archivos que NO deben ser públicos:
    // CVs de los candidatos y llaves de cifrado de las sesiones.
    // En el servidor debe apuntar a un disco permanente y respaldado.
    public static class RutasPrivadas
    {
        public static string Carpeta(IConfiguration configuracion, string contentRootPath)
        {
            var configurada = configuracion["Archivos:CarpetaPrivada"];

            var carpeta = string.IsNullOrWhiteSpace(configurada)
                ? Path.Combine(contentRootPath, "ArchivosPrivados")
                : configurada;

            Directory.CreateDirectory(carpeta);
            return carpeta;
        }
    }
}
