namespace BTP.Web.Helpers
{
    // Comodines (patrones) que limitan qué caracteres acepta cada campo.
    // Se usan en los modelos con [RegularExpression(...)] y en los formularios
    // con el atributo data-comodin="..." (ver wwwroot/js/site.js).
    public static class Comodines
    {
        // Caracteres de las máscaras que se ven en los formularios:
        //   6 = un dígito (0-9)
        //   X = una letra o un número
        //   DD/MM/AAAA = fecha (día, mes y año con números)
        public const string MascaraTelefono = "666-666-6666";
        public const string MascaraRfc = "XXXX666666XXX";
        public const string MascaraFecha = "DD/MM/AAAA";

        // NUMÉRICO: teléfono de 10 dígitos (México), con o sin guiones: 7751234567 o 775-123-4567
        public const string Telefono = @"^([0-9]{10}|[0-9]{3}-[0-9]{3}-[0-9]{4})$";
        public const string MensajeTelefono = "Escribe el teléfono con el formato 666-666-6666 (10 dígitos).";

        // ALFABÉTICO: solo letras (con acentos y ñ), espacios, punto, guion y apóstrofo
        public const string Alfabetico = @"^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ .'\-]+$";
        public const string MensajeAlfabetico = "Solo se permiten letras y espacios.";

        // ALFANUMÉRICO: letras, números, espacios y signos comunes de una dirección o nombre
        public const string Alfanumerico = @"^[A-Za-z0-9ÁÉÍÓÚÜÑáéíóúüñ .,#&'()/\-]+$";
        public const string MensajeAlfanumerico = "Solo se permiten letras, números, espacios y los signos . , # & ( ) / -";

        // ALFANUMÉRICO EN MAYÚSCULAS: RFC (3 o 4 letras, 6 dígitos de fecha y 3 caracteres de homoclave)
        public const string Rfc = @"^[A-ZÑ&]{3,4}[0-9]{6}[A-Z0-9]{3}$";
        public const string MensajeRfc = "Formato de RFC no válido: XXXX666666XXX (3 o 4 letras, 6 números y 3 letras o números).";

        // CONTRASEÑA: mínimo 8 caracteres con minúscula, mayúscula, número y carácter especial
        public const string Contrasena = @"^(?=.*[a-zñ])(?=.*[A-ZÑ])(?=.*[0-9])(?=.*[^A-Za-z0-9ÑñÁÉÍÓÚáéíóú]).{8,}$";
        public const string MensajeContrasena = "La contraseña debe tener mínimo 8 caracteres, con al menos una minúscula, una mayúscula, un número y un carácter especial (por ejemplo ! # $ @).";

        // Deja solo los dígitos: "775-123-4567" -> "7751234567" (así se guarda en la base de datos)
        // Muestra un teléfono de 10 dígitos con la máscara 666-666-6666
        public static string FormatoTelefono(string? valor)
        {
            var digitos = SoloDigitos(valor);

            return digitos.Length == 10
                ? $"{digitos[..3]}-{digitos[3..6]}-{digitos[6..]}"
                : valor ?? string.Empty;
        }

        public static string SoloDigitos(string? valor)
        {
            return new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());
        }
    }
}
