using System.Globalization;
using BTP.Web.Helpers;
using BTP.Web.Models;

namespace BTP.Tests.Unitarias
{
    // Pruebas de los textos y colores que se muestran para cada estatus
    public class EnumHelperTests
    {
        public EnumHelperTests()
        {
            // La app usa formato mexicano ($8,000)
            CultureInfo.CurrentCulture = new CultureInfo("es-MX");
        }

        [Fact]
        public void Nombre_DevuelveElTextoDeDisplay()
        {
            Assert.Equal("No seleccionado", EstatusPostulacion.NoSeleccionado.Nombre());
            Assert.Equal("Híbrido", Modalidad.Hibrido.Nombre());
            Assert.Equal("Pendiente de validación", EstatusEmpresa.Pendiente.Nombre());
        }

        [Theory]
        [InlineData(EstatusVacante.Publicada, "theme-success")]
        [InlineData(EstatusVacante.EnRevision, "theme-warning")]
        [InlineData(EstatusVacante.Rechazada, "theme-danger")]
        [InlineData(EstatusVacante.Cerrada, "theme-secondary")]
        public void Tema_DeVacante_AsignaElColorCorrecto(EstatusVacante estatus, string esperado)
        {
            Assert.Equal(esperado, estatus.Tema());
        }

        [Theory]
        [InlineData(EstatusPostulacion.Contratado, "theme-success")]
        [InlineData(EstatusPostulacion.Entrevista, "theme-primary")]
        [InlineData(EstatusPostulacion.NoSeleccionado, "theme-danger")]
        [InlineData(EstatusPostulacion.Retirada, "theme-secondary")]
        public void Tema_DePostulacion_AsignaElColorCorrecto(EstatusPostulacion estatus, string esperado)
        {
            Assert.Equal(esperado, estatus.Tema());
        }

        [Theory]
        [InlineData(8000, 9500, "$8,000 – $9,500 al mes")]
        [InlineData(7500, null, "Desde $7,500 al mes")]
        [InlineData(null, 9000, "Hasta $9,000 al mes")]
        [InlineData(null, null, "Salario a convenir")]
        public void Salario_FormateaSegunLosDatos(int? minimo, int? maximo, string esperado)
        {
            var texto = EnumHelper.Salario(minimo, maximo);

            Assert.Equal(esperado, texto);
        }
    }
}
