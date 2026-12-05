using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using BTP.Web.Services;

namespace BTP.Tests.Unitarias
{
    // Reglas del módulo de entrevistas (sin base de datos)
    public class EntrevistasReglasTests
    {
        // "Ahora" fijo en Tulancingo: jueves 10 de diciembre de 2026, 12:00
        private static readonly DateTime Ahora = new(2026, 12, 10, 12, 0, 0);

        private static EntrevistaFormulario Valido() => new()
        {
            PostulacionId = 1,
            Fecha = new DateOnly(2026, 12, 15),
            Hora = new TimeOnly(10, 30),
            DuracionMinutos = 30,
            Modalidad = ModalidadEntrevista.Presencial,
            Lugar = "Calle Hidalgo 120, Tulancingo"
        };

        private static List<string> Campos(EntrevistaFormulario formulario) =>
            ReglasEntrevista.Validar(formulario, Ahora).Select(e => e.Campo).ToList();

        [Fact]
        public void Validar_FormularioCorrecto_NoTieneErrores()
        {
            Assert.Empty(ReglasEntrevista.Validar(Valido(), Ahora));
        }

        [Fact]
        public void Validar_FechaPasada_DaError()
        {
            var formulario = Valido();
            formulario.Fecha = new DateOnly(2026, 12, 9);

            Assert.Contains(nameof(EntrevistaFormulario.Fecha), Campos(formulario));
        }

        [Fact]
        public void Validar_HoyAUnaHoraQueYaPaso_DaError()
        {
            var formulario = Valido();
            formulario.Fecha = new DateOnly(2026, 12, 10);
            formulario.Hora = new TimeOnly(11, 0);

            Assert.Contains(nameof(EntrevistaFormulario.Fecha), Campos(formulario));
        }

        [Fact]
        public void Validar_PresencialSinLugar_DaError()
        {
            var formulario = Valido();
            formulario.Lugar = "   ";

            Assert.Contains(nameof(EntrevistaFormulario.Lugar), Campos(formulario));
        }

        [Fact]
        public void Validar_EnLineaSinEnlace_DaError()
        {
            var formulario = Valido();
            formulario.Modalidad = ModalidadEntrevista.EnLinea;
            formulario.Lugar = null;
            formulario.Enlace = null;

            Assert.Contains(nameof(EntrevistaFormulario.Enlace), Campos(formulario));
        }

        [Theory]
        [InlineData("ftp://reuniones.mx/sala")]
        [InlineData("javascript:alert(1)")]
        [InlineData("meet.google.com/abc-defg-hij")]
        public void Validar_EnLineaConEnlaceNoHttp_DaError(string enlace)
        {
            var formulario = Valido();
            formulario.Modalidad = ModalidadEntrevista.EnLinea;
            formulario.Enlace = enlace;

            Assert.Contains(nameof(EntrevistaFormulario.Enlace), Campos(formulario));
        }

        [Fact]
        public void Validar_EnLineaConHttps_EsValido()
        {
            var formulario = Valido();
            formulario.Modalidad = ModalidadEntrevista.EnLinea;
            formulario.Lugar = null;
            formulario.Enlace = "https://meet.google.com/abc-defg-hij";

            Assert.Empty(ReglasEntrevista.Validar(formulario, Ahora));
        }

        [Theory]
        [InlineData(10)]
        [InlineData(121)]
        public void Validar_DuracionFueraDeRango_DaError(int minutos)
        {
            var formulario = Valido();
            formulario.DuracionMinutos = minutos;

            Assert.Contains(nameof(EntrevistaFormulario.DuracionMinutos), Campos(formulario));
        }

        [Fact]
        public void Aplicar_Telefonica_NoGuardaLugarNiEnlace()
        {
            var formulario = Valido();
            formulario.Modalidad = ModalidadEntrevista.Telefonica;
            formulario.Enlace = "https://meet.google.com/x";
            var entrevista = new Entrevista();

            ReglasEntrevista.Aplicar(formulario, entrevista);

            Assert.Null(entrevista.Lugar);
            Assert.Null(entrevista.Enlace);
            Assert.Equal(new DateOnly(2026, 12, 15), entrevista.Fecha);
            Assert.Equal(new TimeOnly(10, 30), entrevista.Hora);
        }

        [Theory]
        [InlineData(EstatusPostulacion.EnRevision, true)]
        [InlineData(EstatusPostulacion.Entrevista, true)]
        [InlineData(EstatusPostulacion.Enviada, false)]
        [InlineData(EstatusPostulacion.Contratado, false)]
        [InlineData(EstatusPostulacion.Retirada, false)]
        public void SoloSeAgendaEnRevisionOEntrevista(EstatusPostulacion estatus, bool permitido)
        {
            Assert.Equal(permitido, ReglasEntrevista.PostulacionPermiteAgendar(estatus));
        }

        // ----- Hora de México -----

        [Fact]
        public void HoraMexico_Hoy_SeCalculaConAmericaMexicoCity()
        {
            // 03:30 UTC del 5 de diciembre = 21:30 del 4 de diciembre en Tulancingo (UTC-6)
            var instante = new DateTimeOffset(2026, 12, 5, 3, 30, 0, TimeSpan.Zero);

            Assert.Equal(new DateOnly(2026, 12, 4), HoraMexico.Hoy(instante));
            Assert.Equal(new DateTime(2026, 12, 4, 21, 30, 0), HoraMexico.Ahora(instante));
        }

        [Fact]
        public void HoraMexico_NoUsaLaHoraDelServidor()
        {
            // La zona es la de México aunque el servidor esté en UTC
            var zona = HoraMexico.Zona;
            var instante = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

            Assert.Equal(TimeSpan.FromHours(-6), zona.GetUtcOffset(instante));
        }

        [Fact]
        public void HoraMexico_DesdeUtc_ConvierteFechasDeLaCola()
        {
            var utc = new DateTime(2026, 12, 10, 18, 0, 0, DateTimeKind.Utc);

            Assert.Equal(new DateTime(2026, 12, 10, 12, 0, 0), HoraMexico.DesdeUtc(utc));
        }
    }
}
