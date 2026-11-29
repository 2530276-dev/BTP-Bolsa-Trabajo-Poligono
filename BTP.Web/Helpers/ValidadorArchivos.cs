using Microsoft.AspNetCore.Http;

namespace BTP.Web.Helpers
{
    // BTP-RNN-03 / BTP-RI-04: formatos de archivo que acepta BTP
    public enum FormatoArchivo
    {
        Pdf,
        Jpg,
        Png
    }

    // Resultado de revisar un archivo: si es válido, su formato real; si no, el motivo exacto
    public class ResultadoArchivo
    {
        public bool EsValido => Error == null;

        public string? Error { get; init; }

        public FormatoArchivo? Formato { get; init; }

        public static ResultadoArchivo Valido(FormatoArchivo formato) => new() { Formato = formato };

        public static ResultadoArchivo Invalido(string motivo) => new() { Error = motivo };
    }

    // BTP-RNN-03 / BTP-RI-04: revisa tamaño y tipo de archivo por su CONTENIDO real
    // (la "firma" de los primeros bytes), no solo por la extensión del nombre.
    public static class ValidadorArchivos
    {
        public const long MegaByte = 1024 * 1024;

        // BTP-RN-06: constancias de talleres
        public const long MaximoConstancia = 2 * MegaByte;

        // BTP-RN-07: fotos del portafolio
        public const long MaximoFoto = 3 * MegaByte;
        public const int MaximoFotos = 8;

        public static readonly FormatoArchivo[] FormatosConstancia = { FormatoArchivo.Pdf, FormatoArchivo.Jpg, FormatoArchivo.Png };
        public static readonly FormatoArchivo[] FormatosFoto = { FormatoArchivo.Jpg, FormatoArchivo.Png };

        public static async Task<ResultadoArchivo> ValidarAsync(IFormFile? archivo, long tamanioMaximo, params FormatoArchivo[] permitidos)
        {
            var nombresPermitidos = Lista(permitidos);

            if (archivo == null || archivo.Length == 0)
            {
                return ResultadoArchivo.Invalido($"Selecciona un archivo {nombresPermitidos}.");
            }

            if (archivo.Length > tamanioMaximo)
            {
                return ResultadoArchivo.Invalido(
                    $"El archivo pesa {Megas(archivo.Length)} y el máximo permitido es {Megas(tamanioMaximo)}.");
            }

            var encabezado = new byte[8];
            int leidos;

            await using (var flujo = archivo.OpenReadStream())
            {
                leidos = await flujo.ReadAsync(encabezado.AsMemory(0, encabezado.Length));
            }

            var formato = Detectar(encabezado, leidos);
            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();

            if (formato == null)
            {
                return ResultadoArchivo.Invalido(
                    $"El contenido del archivo no es {nombresPermitidos} válido"
                    + (string.IsNullOrEmpty(extension) ? "." : $", aunque su nombre termine en {extension}."));
            }

            if (!permitidos.Contains(formato.Value))
            {
                return ResultadoArchivo.Invalido(
                    $"Formato no permitido: el archivo es {Nombre(formato.Value)} y aquí solo se acepta {nombresPermitidos}.");
            }

            return ResultadoArchivo.Valido(formato.Value);
        }

        // Firmas: PDF = %PDF · JPG = FF D8 FF · PNG = 89 50 4E 47 0D 0A 1A 0A
        public static FormatoArchivo? Detectar(byte[] b, int leidos)
        {
            if (leidos >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46)
            {
                return FormatoArchivo.Pdf;
            }

            if (leidos >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                return FormatoArchivo.Jpg;
            }

            if (leidos >= 8
                && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A)
            {
                return FormatoArchivo.Png;
            }

            return null;
        }

        public static string Extension(FormatoArchivo formato) => formato switch
        {
            FormatoArchivo.Pdf => ".pdf",
            FormatoArchivo.Jpg => ".jpg",
            _ => ".png"
        };

        public static string TipoMime(FormatoArchivo formato) => formato switch
        {
            FormatoArchivo.Pdf => "application/pdf",
            FormatoArchivo.Jpg => "image/jpeg",
            _ => "image/png"
        };

        // Valor para el atributo accept del <input type="file">
        public static string Accept(params FormatoArchivo[] formatos) =>
            string.Join(",", formatos.Select(f => TipoMime(f) + "," + Extension(f) + (f == FormatoArchivo.Jpg ? ",.jpeg" : "")));

        public static string Nombre(FormatoArchivo formato) => formato switch
        {
            FormatoArchivo.Pdf => "PDF",
            FormatoArchivo.Jpg => "JPG",
            _ => "PNG"
        };

        // "PDF, JPG o PNG"
        public static string Lista(IEnumerable<FormatoArchivo> formatos)
        {
            var nombres = formatos.Select(Nombre).ToList();

            return nombres.Count == 1
                ? nombres[0]
                : string.Join(", ", nombres.Take(nombres.Count - 1)) + " o " + nombres[^1];
        }

        // Tamaño legible: "850 KB" o "2.5 MB"
        public static string Megas(long bytes)
        {
            var cultura = System.Globalization.CultureInfo.GetCultureInfo("es-MX");

            return bytes < MegaByte
                ? Math.Max(1, (int)Math.Ceiling(bytes / 1024.0)) + " KB"
                : (bytes / (double)MegaByte).ToString("0.#", cultura) + " MB";
        }
    }
}
