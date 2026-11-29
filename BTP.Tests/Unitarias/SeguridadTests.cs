using BTP.Tests.Apoyo;
using BTP.Web.Helpers;

namespace BTP.Tests.Unitarias
{
    // BTP-RNN-01 (bloqueo por intentos), BTP-RNN-07 (inactividad) y BTP-RNN-08 (mensaje de suspensión)
    public class SeguridadTests : IDisposable
    {
        private readonly Escenario _e = new();

        // BTP-RNN-01: con 2 intentos fallidos todavía puede entrar
        [Fact]
        public async Task DosIntentosFallidos_NoBloqueanLaCuenta()
        {
            var usuario = await _e.CrearUsuarioAsync("maria@correo.mx");

            await _e.Usuarios.AccessFailedAsync(usuario);
            await _e.Usuarios.AccessFailedAsync(usuario);

            Assert.False(await _e.Usuarios.IsLockedOutAsync(usuario));
            Assert.Equal(2, await _e.Usuarios.GetAccessFailedCountAsync(usuario));
        }

        // BTP-RNN-01: al tercer intento se bloquea 10 minutos
        [Fact]
        public async Task TresIntentosFallidos_BloqueanLaCuentaDiezMinutos()
        {
            var usuario = await _e.CrearUsuarioAsync("maria@correo.mx");

            for (var i = 0; i < Seguridad.IntentosMaximos; i++)
            {
                await _e.Usuarios.AccessFailedAsync(usuario);
            }

            Assert.True(await _e.Usuarios.IsLockedOutAsync(usuario));

            var fin = await _e.Usuarios.GetLockoutEndDateAsync(usuario);
            var minutos = (fin!.Value - DateTimeOffset.UtcNow).TotalMinutes;
            Assert.True(minutos > 9 && minutos <= 10, $"El bloqueo dura {minutos:0.0} minutos");
        }

        [Fact]
        public void IntentosMaximos_SonTres()
        {
            Assert.Equal(3, Seguridad.IntentosMaximos);
            Assert.Equal(10, Seguridad.MinutosBloqueo);
        }

        // BTP-RNN-01: el mensaje dice cuánto falta
        [Theory]
        [InlineData(10, "Intenta de nuevo en 10 minutos.")]
        [InlineData(4.2, "Intenta de nuevo en 5 minutos.")]
        [InlineData(0.5, "Intenta de nuevo en 1 minuto.")]
        public void MensajeBloqueo_DiceElTiempoRestante(double minutosRestantes, string esperado)
        {
            var ahora = DateTimeOffset.Now;

            var mensaje = Seguridad.MensajeBloqueo(ahora.AddMinutes(minutosRestantes), ahora);

            Assert.StartsWith("Por seguridad bloqueamos tu cuenta después de 3 intentos fallidos.", mensaje);
            Assert.EndsWith(esperado, mensaje);
        }

        [Theory]
        [InlineData(1, "Te quedan 2 intentos")]
        [InlineData(2, "Te queda 1 intento")]
        public void MensajeIntentosRestantes_AvisaCuantosQuedan(int fallidos, string esperado)
        {
            Assert.Contains(esperado, Seguridad.MensajeIntentosRestantes(fallidos));
        }

        // BTP-RN-19 / BTP-RNN-08: una cuenta suspendida ve el motivo, aunque también tenga bloqueo
        [Fact]
        public void MensajeAcceso_CuentaSuspendida_MuestraElMotivo()
        {
            var estado = new ApplicationUserEstado("Publicó contenido ofensivo", DateTimeOffset.MaxValue);

            var mensaje = Seguridad.MensajeAcceso(estado, DateTimeOffset.Now);

            Assert.Equal("Tu cuenta está suspendida. Motivo: Publicó contenido ofensivo. Si crees que es un error, comunícate con el Centro.", mensaje);
        }

        [Fact]
        public void MensajeAcceso_CuentaSinRestricciones_EsNull()
        {
            Assert.Null(Seguridad.MensajeAcceso(new ApplicationUserEstado(null, null), DateTimeOffset.Now));
        }

        // BTP-RNN-07: 15 minutos de inactividad con aviso al minuto 14
        [Fact]
        public void Inactividad_EsDe15MinutosConAvisoAlMinuto14()
        {
            Assert.Equal(15, Seguridad.MinutosInactividad);
            Assert.Equal(14, Seguridad.MinutosAviso);
        }

        public void Dispose() => _e.Dispose();
    }
}
