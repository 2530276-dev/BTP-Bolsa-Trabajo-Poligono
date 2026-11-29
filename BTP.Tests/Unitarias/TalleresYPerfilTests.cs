using System.ComponentModel.DataAnnotations;
using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Tests.Unitarias
{
    // BTP-RN-02 y BTP-RN-05: persona de contacto del negocio y disponibilidad del participante
    public class TalleresYPerfilTests
    {
        private static List<ValidationResult> Validar(object modelo)
        {
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
            return resultados;
        }

        private static Empresa Negocio(string personaContacto) => new()
        {
            NombreComercial = "Barbería Don Chuy",
            Giro = "Barbería",
            PersonaContacto = personaContacto,
            Telefono = "7751234567",
            CorreoContacto = "contacto@donchuy.mx",
            Direccion = "Calle Hidalgo 120"
        };

        // BTP-RN-02
        [Fact]
        public void Empresa_SinPersonaDeContacto_NoEsValida()
        {
            var errores = Validar(Negocio(""));

            Assert.Contains(errores, e => e.MemberNames.Contains(nameof(Empresa.PersonaContacto)));
            Assert.Contains(errores, e => e.ErrorMessage == "Escribe el nombre de la persona de contacto.");
        }

        // BTP-RN-02: solo letras
        [Theory]
        [InlineData("Luis 2")]
        [InlineData("contacto@donchuy.mx")]
        public void Empresa_PersonaDeContactoConNumerosOSimbolos_NoEsValida(string persona)
        {
            Assert.Contains(Validar(Negocio(persona)), e => e.MemberNames.Contains(nameof(Empresa.PersonaContacto)));
        }

        [Fact]
        public void Empresa_PersonaDeContactoConAcentos_EsValida()
        {
            Assert.Empty(Validar(Negocio("José Ángel Núñez")));
        }

        // BTP-RN-05: disponibilidad de horario combinada
        [Fact]
        public void Horario_CombinarYSeparar_ConservaLasFranjasElegidas()
        {
            var combinado = EnumHelper.Combinar(new[] { Horario.Manana, Horario.FinesDeSemana });

            Assert.Equal(Horario.Manana | Horario.FinesDeSemana, combinado);
            Assert.True(combinado.Separar().SequenceEqual(new[] { Horario.Manana, Horario.FinesDeSemana }));
            Assert.Equal("Mañana, Fines de semana", combinado.Texto());
        }

        [Fact]
        public void Horario_SinFranjas_DiceSinIndicar()
        {
            Assert.Equal(Horario.Ninguno, EnumHelper.Combinar(null));
            Assert.Equal("Sin indicar", Horario.Ninguno.Texto());
        }

        // BTP-RN-13: la privacidad viene apagada por defecto
        [Fact]
        public void Candidato_Nuevo_NoMuestraSuPerfilNiSusDatosDeContacto()
        {
            var candidato = new Candidato();

            Assert.False(candidato.MostrarPerfilANegocios);
            Assert.False(candidato.MostrarTelefono);
            Assert.False(candidato.MostrarCorreo);
        }
    }
}
