namespace BTP.Web.Helpers
{
    // Hora de Tulancingo (America/Mexico_City).
    // Render y otros servidores trabajan en UTC: "hoy" y "ahora" se calculan siempre con la hora de México,
    // no con la del servidor. México no cambia de horario desde 2022 (UTC-6 todo el año).
    public static class HoraMexico
    {
        public const string IdZona = "America/Mexico_City";

        // Zona horaria de México. En Windows sin datos IANA se usa el nombre de Windows.
        public static readonly TimeZoneInfo Zona = BuscarZona();

        // Fecha y hora actuales en México
        public static DateTime Ahora()
        {
            return Ahora(DateTimeOffset.UtcNow);
        }

        // Fecha y hora en México para un instante dado (las pruebas lo usan con un instante fijo)
        public static DateTime Ahora(DateTimeOffset instante)
        {
            return TimeZoneInfo.ConvertTime(instante, Zona).DateTime;
        }

        // Fecha de hoy en México
        public static DateOnly Hoy()
        {
            return Hoy(DateTimeOffset.UtcNow);
        }

        public static DateOnly Hoy(DateTimeOffset instante)
        {
            return DateOnly.FromDateTime(Ahora(instante));
        }

        // Convierte una fecha guardada en UTC (por ejemplo, de la cola de envíos a COP) a hora de México
        public static DateTime DesdeUtc(DateTime fechaUtc)
        {
            var utc = DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utc, Zona);
        }

        private static TimeZoneInfo BuscarZona()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(IdZona);
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time (Mexico)");
            }
        }
    }
}
