using System.ComponentModel.DataAnnotations;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;

namespace BTP.Tests.Unitarias
{
    // Pruebas de las Data Annotations de los modelos y formularios
    public class ValidacionModelosTests
    {
        private static List<ValidationResult> Validar(object modelo)
        {
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);
            return resultados;
        }

        private static bool TieneErrorEn(List<ValidationResult> errores, string propiedad)
        {
            return errores.Any(e => e.MemberNames.Contains(propiedad));
        }

        private static Empresa EmpresaValida() => new()
        {
            NombreComercial = "Karla Nails Studio",
            Giro = "Uñas y belleza",
            PersonaContacto = "Karla Olvera",
            Telefono = "7757654321",
            CorreoContacto = "citas@karlanails.mx",
            Direccion = "Av. 21 de Marzo 45"
        };

        [Fact]
        public void Empresa_ConDatosCompletos_EsValida()
        {
            Assert.Empty(Validar(EmpresaValida()));
        }

        [Fact]
        public void Empresa_SinNombreComercial_NoEsValida()
        {
            var empresa = EmpresaValida();
            empresa.NombreComercial = "";

            Assert.True(TieneErrorEn(Validar(empresa), nameof(Empresa.NombreComercial)));
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("TTU0501019")]
        [InlineData("ttu0501019a3")]
        public void Empresa_RfcConFormatoIncorrecto_NoEsValida(string rfc)
        {
            var empresa = EmpresaValida();
            empresa.Rfc = rfc;

            Assert.True(TieneErrorEn(Validar(empresa), nameof(Empresa.Rfc)));
        }

        [Fact]
        public void Empresa_RfcCorrecto_EsValida()
        {
            var empresa = EmpresaValida();
            empresa.Rfc = "TTU0501019A3";

            Assert.Empty(Validar(empresa));
        }

        [Fact]
        public void Empresa_CorreoDeContactoInvalido_NoEsValida()
        {
            var empresa = EmpresaValida();
            empresa.CorreoContacto = "no-es-correo";

            Assert.True(TieneErrorEn(Validar(empresa), nameof(Empresa.CorreoContacto)));
        }

        [Theory]
        [InlineData("bi-scissors", true)]
        [InlineData("bi-hand-index-thumb", true)]
        [InlineData("tijeras", false)]
        [InlineData("bi scissors", false)]
        public void Categoria_ValidaElNombreDelIcono(string icono, bool esValido)
        {
            var categoria = new Categoria { Nombre = "Barbería", Icono = icono };

            Assert.Equal(esValido, !TieneErrorEn(Validar(categoria), nameof(Categoria.Icono)));
        }

        [Fact]
        public void Registro_ContrasenasDiferentes_NoEsValido()
        {
            var registro = new RegistroViewModel
            {
                NombreCompleto = "Rosa Pérez",
                Email = "rosa@correo.mx",
                Password = "Rosa2026x!",
                ConfirmarPassword = "Otra2026x!"
            };

            Assert.True(TieneErrorEn(Validar(registro), nameof(RegistroViewModel.ConfirmarPassword)));
        }

        [Fact]
        public void Registro_ContrasenaCorta_NoEsValido()
        {
            var registro = new RegistroViewModel
            {
                NombreCompleto = "Rosa Pérez",
                Email = "rosa@correo.mx",
                Password = "corta",
                ConfirmarPassword = "corta"
            };

            Assert.True(TieneErrorEn(Validar(registro), nameof(RegistroViewModel.Password)));
        }

        [Fact]
        public void Candidato_SinColoniaNiTelefono_NoEsValido()
        {
            var candidato = new Candidato { NombreCompleto = "Rosa Pérez" };

            var errores = Validar(candidato);

            Assert.True(TieneErrorEn(errores, nameof(Candidato.Colonia)));
            Assert.True(TieneErrorEn(errores, nameof(Candidato.Telefono)));
        }

        [Fact]
        public void Postulacion_MensajeDeMasDe1000Caracteres_NoEsValida()
        {
            var postulacion = new Postulacion { Mensaje = new string('a', 1001) };

            Assert.True(TieneErrorEn(Validar(postulacion), nameof(Postulacion.Mensaje)));
        }

        [Fact]
        public void Vacante_SinTituloNiCategoria_NoEsValida()
        {
            var vacante = new Vacante { Titulo = "", CategoriaId = null };

            var errores = Validar(vacante);

            Assert.True(TieneErrorEn(errores, nameof(Vacante.Titulo)));
            Assert.True(TieneErrorEn(errores, nameof(Vacante.CategoriaId)));
        }
    }
}
