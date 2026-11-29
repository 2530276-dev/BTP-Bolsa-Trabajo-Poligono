using Microsoft.AspNetCore.Identity;

namespace BTP.Web.Helpers
{
    // Reglas de seguridad de las cuentas. Program.cs y las pruebas usan esta misma configuración.
    public static class Seguridad
    {
        // BTP-RNN-01: 3 intentos fallidos seguidos bloquean la cuenta 10 minutos
        public const int IntentosMaximos = 3;
        public const int MinutosBloqueo = 10;

        // BTP-RNN-07: la sesión se cierra tras 15 minutos sin actividad; se avisa 1 minuto antes
        public const int MinutosInactividad = 15;
        public const int MinutosAviso = 14;

        public static void ConfigurarIdentity(IdentityOptions opciones)
        {
            opciones.User.RequireUniqueEmail = true;
            opciones.SignIn.RequireConfirmedAccount = false;

            opciones.Password.RequiredLength = 8;
            opciones.Password.RequireDigit = true;
            opciones.Password.RequireLowercase = true;
            opciones.Password.RequireUppercase = true;
            opciones.Password.RequireNonAlphanumeric = true;

            opciones.Lockout.AllowedForNewUsers = true;
            opciones.Lockout.MaxFailedAccessAttempts = IntentosMaximos;
            opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(MinutosBloqueo);
        }

        // BTP-RNN-01: mensaje con el tiempo que falta para volver a intentar
        public static string MensajeBloqueo(DateTimeOffset? finBloqueo, DateTimeOffset ahora)
        {
            var minutos = finBloqueo.HasValue
                ? Math.Max(1, (int)Math.Ceiling((finBloqueo.Value - ahora).TotalMinutes))
                : MinutosBloqueo;

            return $"Por seguridad bloqueamos tu cuenta después de {IntentosMaximos} intentos fallidos. "
                + $"Intenta de nuevo en {minutos} {(minutos == 1 ? "minuto" : "minutos")}.";
        }

        // BTP-RNN-01: aviso de intentos restantes después de una contraseña incorrecta
        public static string MensajeIntentosRestantes(int intentosFallidos)
        {
            var restantes = IntentosMaximos - intentosFallidos;

            return restantes == 1
                ? $"Correo o contraseña incorrectos. Te queda 1 intento antes de que la cuenta se bloquee {MinutosBloqueo} minutos."
                : $"Correo o contraseña incorrectos. Te quedan {restantes} intentos antes de que la cuenta se bloquee {MinutosBloqueo} minutos.";
        }

        // BTP-RN-19 / BTP-RNN-08: lo que ve una cuenta suspendida al intentar entrar
        public static string MensajeSuspension(string motivo) =>
            $"Tu cuenta está suspendida. Motivo: {motivo} Si crees que es un error, comunícate con el Centro.";

        // Si la cuenta está suspendida o bloqueada, el mensaje que se muestra; si no, null
        public static string? MensajeAcceso(ApplicationUserEstado usuario, DateTimeOffset ahora)
        {
            if (!string.IsNullOrWhiteSpace(usuario.MotivoSuspension))
            {
                return MensajeSuspension(usuario.MotivoSuspension.TrimEnd('.') + ".");
            }

            if (usuario.FinBloqueo.HasValue && usuario.FinBloqueo > ahora)
            {
                return MensajeBloqueo(usuario.FinBloqueo, ahora);
            }

            return null;
        }
    }

    // Datos mínimos para decidir qué mensaje ver al intentar entrar
    public record ApplicationUserEstado(string? MotivoSuspension, DateTimeOffset? FinBloqueo);
}
