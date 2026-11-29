using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;

namespace BTP.Tests.Unitarias
{
    // Comodines de captura: numérico, alfabético, alfanumérico y RFC
    public class ComodinesTests
    {
        private static bool Cumple(string patron, string valor) => Regex.IsMatch(valor, patron);

        // ----- NUMÉRICO (teléfono con máscara 666-666-6666) -----

        [Theory]
        [InlineData("7751234567", true)]      // como se guarda
        [InlineData("775-123-4567", true)]    // como se ve con la máscara
        [InlineData("775123456", false)]      // 9 dígitos
        [InlineData("77512345678", false)]    // 11 dígitos
        [InlineData("775-12-34567", false)]   // guiones en otra posición
        [InlineData("775 123 4567", false)]   // espacios
        [InlineData("77512a4567", false)]     // letra
        public void Telefono_DiezDigitosConOSinMascara(string valor, bool esperado)
        {
            Assert.Equal(esperado, Cumple(Comodines.Telefono, valor));
        }

        [Theory]
        [InlineData("775-123-4567", "7751234567")]
        [InlineData("7751234567", "7751234567")]
        [InlineData(null, "")]
        public void SoloDigitos_QuitaLaMascara(string? valor, string esperado)
        {
            Assert.Equal(esperado, Comodines.SoloDigitos(valor));
        }

        [Fact]
        public void Mascaras_UsanSeisParaNumerosYXParaAlfanumericos()
        {
            Assert.Equal("666-666-6666", Comodines.MascaraTelefono);
            Assert.Equal("XXXX666666XXX", Comodines.MascaraRfc);
            Assert.Equal("DD/MM/AAAA", Comodines.MascaraFecha);
        }

        // ----- FECHA (DD/MM/AAAA con la cultura es-MX de la app) -----

        [Theory]
        [InlineData("14/05/2001", 2001, 5, 14)]
        [InlineData("01/12/2026", 2026, 12, 1)]
        public void Fecha_DDMMAAAA_SeInterpretaCorrectamente(string texto, int anio, int mes, int dia)
        {
            var fecha = DateTime.Parse(texto, new CultureInfo("es-MX"));

            Assert.Equal(new DateTime(anio, mes, dia), fecha);
        }

        [Theory]
        [InlineData("31/02/2026")]   // febrero no tiene 31
        [InlineData("14/13/2001")]   // no existe el mes 13
        public void Fecha_Inexistente_NoSeAcepta(string texto)
        {
            Assert.False(DateTime.TryParse(texto, new CultureInfo("es-MX"), DateTimeStyles.None, out _));
        }

        // ----- ALFABÉTICO (nombres, giro, categoría) -----

        [Theory]
        [InlineData("María Fernanda López", true)]
        [InlineData("JOSUE JOEL MACIAS ORTEGA", true)]
        [InlineData("Ñandú Pérez-Gómez", true)]
        [InlineData("Uñas y belleza", true)]
        [InlineData("Rosa123", false)]
        [InlineData("Rosa@correo", false)]
        [InlineData("<script>", false)]
        public void Alfabetico_SoloLetrasYEspacios(string valor, bool esperado)
        {
            Assert.Equal(esperado, Cumple(Comodines.Alfabetico, valor));
        }

        // ----- ALFANUMÉRICO (dirección, colonia, puesto, nombre comercial) -----

        [Theory]
        [InlineData("Calle Hidalgo 120, Col. Centro", true)]
        [InlineData("Av. 21 de Marzo #45", true)]
        [InlineData("Ayudante de barbería (fines de semana)", true)]
        [InlineData("Textiles Tulancingo S.A. de C.V.", true)]
        [InlineData("Calle <b>Hidalgo</b>", false)]
        [InlineData("Precio $500", false)]
        [InlineData("Barbería; DROP TABLE", false)]
        public void Alfanumerico_LetrasNumerosYSignosComunes(string valor, bool esperado)
        {
            Assert.Equal(esperado, Cumple(Comodines.Alfanumerico, valor));
        }

        // ----- RFC (alfanumérico en mayúsculas) -----

        [Theory]
        [InlineData("TTU0501019A3", true)]     // persona moral (12)
        [InlineData("MAOJ010514AB1", true)]    // persona física (13)
        [InlineData("ttu0501019a3", false)]    // minúsculas
        [InlineData("TT0501019A3", false)]     // solo 2 letras
        [InlineData("TTU05010A9A3", false)]    // letra en la fecha
        public void Rfc_FormatoCorrecto(string valor, bool esperado)
        {
            Assert.Equal(esperado, Cumple(Comodines.Rfc, valor));
        }

        // ----- CONTRASEÑA (8+ caracteres, minúscula, mayúscula, número y especial) -----

        [Theory]
        [InlineData("Demo1234!", true)]
        [InlineData("Polígono#2026", true)]
        [InlineData("Demo1234", false)]      // sin carácter especial
        [InlineData("demo1234!", false)]     // sin mayúscula
        [InlineData("DEMO1234!", false)]     // sin minúscula
        [InlineData("Demostrar!", false)]    // sin número
        [InlineData("De1!", false)]          // menos de 8 caracteres
        public void Contrasena_CumpleLasCincoReglas(string valor, bool esperado)
        {
            Assert.Equal(esperado, Cumple(Comodines.Contrasena, valor));
        }

        [Fact]
        public void Registro_ContrasenaSinCaracterEspecial_NoEsValida()
        {
            var registro = new RegistroViewModel
            {
                NombreCompleto = "Rosa Pérez",
                Email = "rosa@correo.mx",
                Password = "Rosa2026x",
                ConfirmarPassword = "Rosa2026x"
            };

            var error = Assert.Single(Validar(registro));
            Assert.Equal(Comodines.MensajeContrasena, error.ErrorMessage);
        }

        [Fact]
        public void IniciarSesion_NoExigeLasReglas_ParaNoBloquearCuentasExistentes()
        {
            var login = new IniciarSesionViewModel
            {
                Email = "candidato@demo.mx",
                Password = "Demo1234"
            };

            Assert.Empty(Validar(login));
        }

        // ----- Los modelos usan los comodines -----

        private static List<ValidationResult> Validar(object modelo)
        {
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
            return resultados;
        }

        [Fact]
        public void Candidato_TelefonoIncompleto_NoEsValido()
        {
            var candidato = new Candidato
            {
                NombreCompleto = "Rosa Pérez",
                Telefono = "775-111-22",
                Colonia = "Centro"
            };

            var error = Assert.Single(Validar(candidato));
            Assert.Equal(Comodines.MensajeTelefono, error.ErrorMessage);
        }

        [Fact]
        public void Candidato_NombreConNumeros_NoEsValido()
        {
            var candidato = new Candidato
            {
                NombreCompleto = "Rosa 2026",
                Telefono = "7751112233",
                Colonia = "Centro"
            };

            var error = Assert.Single(Validar(candidato));
            Assert.Equal(Comodines.MensajeAlfabetico, error.ErrorMessage);
        }

        [Fact]
        public void Registro_NombreConSimbolos_NoEsValido()
        {
            var registro = new RegistroViewModel
            {
                NombreCompleto = "Rosa_<b>",
                Email = "rosa@correo.mx",
                Password = "Rosa2026x!",
                ConfirmarPassword = "Rosa2026x!"
            };

            Assert.Contains(Validar(registro), e => e.MemberNames.Contains(nameof(RegistroViewModel.NombreCompleto)));
        }

        [Fact]
        public void Empresa_DireccionConHtml_NoEsValida()
        {
            var empresa = new Empresa
            {
                NombreComercial = "Barbería Don Chuy",
                Giro = "Barbería",
                PersonaContacto = "Luis Hernández",
                Telefono = "7751234567",
                CorreoContacto = "contacto@donchuy.mx",
                Direccion = "<script>alert(1)</script>"
            };

            var error = Assert.Single(Validar(empresa));
            Assert.Equal(Comodines.MensajeAlfanumerico, error.ErrorMessage);
        }
    }
}
