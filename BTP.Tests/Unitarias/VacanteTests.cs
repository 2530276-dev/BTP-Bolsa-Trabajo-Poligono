using System.ComponentModel.DataAnnotations;
using BTP.Web.Models;

namespace BTP.Tests.Unitarias
{
    // Reglas propias de la vacante: vigencia y validaciones de salario y fecha
    public class VacanteTests
    {
        private static List<ValidationResult> Validar(Vacante vacante)
        {
            return vacante.Validate(new ValidationContext(vacante)).ToList();
        }

        [Fact]
        public void Validate_SalarioMinimoMayorQueMaximo_DaError()
        {
            var vacante = new Vacante { SalarioMinimo = 9000, SalarioMaximo = 8000 };

            var errores = Validar(vacante);

            Assert.Single(errores);
            Assert.Contains(nameof(Vacante.SalarioMinimo), errores[0].MemberNames);
        }

        [Fact]
        public void Validate_FechaDeCierreEnElPasado_DaError()
        {
            var vacante = new Vacante { FechaCierre = DateTime.Today.AddDays(-1) };

            var errores = Validar(vacante);

            Assert.Single(errores);
            Assert.Contains(nameof(Vacante.FechaCierre), errores[0].MemberNames);
        }

        [Fact]
        public void Validate_DatosCorrectos_NoDaErrores()
        {
            var vacante = new Vacante
            {
                SalarioMinimo = 8000,
                SalarioMaximo = 9500,
                FechaCierre = DateTime.Today.AddDays(10)
            };

            Assert.Empty(Validar(vacante));
        }

        [Fact]
        public void EstaVigente_PublicadaSinFechaDeCierre_EsVerdadero()
        {
            var vacante = new Vacante { Estatus = EstatusVacante.Publicada, FechaCierre = null };

            Assert.True(vacante.EstaVigente);
        }

        [Fact]
        public void EstaVigente_PublicadaQueCierraHoy_EsVerdadero()
        {
            var vacante = new Vacante { Estatus = EstatusVacante.Publicada, FechaCierre = DateTime.Today };

            Assert.True(vacante.EstaVigente);
        }

        [Fact]
        public void EstaVigente_PublicadaVencida_EsFalso()
        {
            var vacante = new Vacante { Estatus = EstatusVacante.Publicada, FechaCierre = DateTime.Today.AddDays(-1) };

            Assert.False(vacante.EstaVigente);
        }

        [Theory]
        [InlineData(EstatusVacante.EnRevision)]
        [InlineData(EstatusVacante.Rechazada)]
        [InlineData(EstatusVacante.Cerrada)]
        public void EstaVigente_SiNoEstaPublicada_EsFalso(EstatusVacante estatus)
        {
            var vacante = new Vacante { Estatus = estatus };

            Assert.False(vacante.EstaVigente);
        }
    }
}
