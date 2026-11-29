using Microsoft.AspNetCore.Http;

namespace BTP.Tests.Apoyo
{
    // Archivos en memoria para probar subidas (con la firma real de cada formato)
    public static class Archivos
    {
        public static readonly byte[] FirmaPdf = { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37 };
        public static readonly byte[] FirmaJpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };
        public static readonly byte[] FirmaPng = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        public static readonly byte[] FirmaExe = { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };

        public static IFormFile Crear(string nombre, byte[] firma, long tamanio = 1024)
        {
            var contenido = new byte[Math.Max(tamanio, firma.Length)];
            Array.Copy(firma, contenido, firma.Length);

            var flujo = new MemoryStream(contenido);
            return new FormFile(flujo, 0, contenido.Length, "Archivo", nombre);
        }
    }
}
