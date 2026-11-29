using BTP.Tests.Apoyo;
using BTP.Web.Controllers;
using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using AdminTalleres = BTP.Web.Areas.Admin.Controllers.CategoriasController;

namespace BTP.Tests.Controladores
{
    // BTP-RN-17 (catálogo de talleres) y BTP-RN-05 (perfil del participante)
    public class TalleresYPerfilControllerTests : IDisposable
    {
        private readonly Escenario _e = new();
        private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "BTP_Perfil_" + Guid.NewGuid().ToString("N"));

        private CandidatosController ControladorCandidatos(ApplicationUser usuario)
        {
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Archivos:CarpetaPrivada"] = _carpeta })
                .Build();

            return _e.Preparar(
                new CandidatosController(_e.Db, _e.Usuarios, new EntornoFalso(_carpeta), configuracion),
                usuario,
                Roles.Candidato);
        }

        // BTP-RN-17
        [Fact]
        public async Task CambiarEstado_DesactivaYActivaElTaller()
        {
            var taller = await _e.CrearCategoriaAsync("Barbería");
            var controlador = _e.Preparar(new AdminTalleres(_e.Db), null);

            await controlador.CambiarEstado(taller.Id);
            Assert.True((await _e.Db.Categorias.FindAsync(taller.Id))!.Inactivo);

            await controlador.CambiarEstado(taller.Id);
            Assert.False((await _e.Db.Categorias.FindAsync(taller.Id))!.Inactivo);
        }

        // BTP-RN-17: un taller con participantes no se borra (se desactiva)
        [Fact]
        public async Task Eliminar_TallerConParticipantes_NoSeBorra()
        {
            var taller = await _e.CrearCategoriaAsync("Velas y artesanías");
            var candidato = await _e.CrearCandidatoAsync(await _e.CrearUsuarioAsync("daniela@correo.mx"));
            _e.Db.TalleresCursados.Add(new TallerCursado { CandidatoId = candidato.Id, CategoriaId = taller.Id });
            await _e.Db.SaveChangesAsync();

            var controlador = _e.Preparar(new AdminTalleres(_e.Db), null);
            await controlador.EliminarConfirmado(taller.Id);

            Assert.NotNull(await _e.Db.Categorias.FindAsync(taller.Id));
            Assert.Contains("desactívalo", controlador.TempData["Error"]!.ToString());
        }

        // BTP-RN-05: guarda talleres cursados, disponibilidad y privacidad
        [Fact]
        public async Task Perfil_GuardaTalleresDisponibilidadYPrivacidad()
        {
            var unas = await _e.CrearCategoriaAsync("Uñas y belleza");
            var senas = await _e.CrearCategoriaAsync("Lengua de Señas Mexicana");
            var usuario = await _e.CrearUsuarioAsync("maria@correo.mx", "María Fernanda López");
            var candidato = await _e.CrearCandidatoAsync(usuario);

            candidato.MostrarPerfilANegocios = true;
            candidato.MostrarTelefono = true;

            var modelo = new PerfilCandidatoViewModel
            {
                Candidato = candidato,
                TalleresSeleccionados = new List<int> { unas.Id, senas.Id },
                HorariosSeleccionados = new List<Horario> { Horario.Manana, Horario.Tarde }
            };

            var resultado = await ControladorCandidatos(usuario).Perfil(modelo);

            Assert.IsType<RedirectToActionResult>(resultado);
            var guardado = await _e.Db.Candidatos.Include(c => c.TalleresCursados).FirstAsync(c => c.Id == candidato.Id);
            Assert.Equal(2, guardado.TalleresCursados.Count);
            Assert.Equal(Horario.Manana | Horario.Tarde, guardado.Disponibilidad);
            Assert.True(guardado.MostrarPerfilANegocios);
            Assert.True(guardado.MostrarTelefono);
            Assert.False(guardado.MostrarCorreo);
        }

        // BTP-RN-05: al desmarcar un taller se quita
        [Fact]
        public async Task Perfil_DesmarcarTaller_LoQuita()
        {
            var unas = await _e.CrearCategoriaAsync("Uñas y belleza");
            var barberia = await _e.CrearCategoriaAsync("Barbería");
            var usuario = await _e.CrearUsuarioAsync("maria@correo.mx");
            var candidato = await _e.CrearCandidatoAsync(usuario);
            _e.Db.TalleresCursados.Add(new TallerCursado { CandidatoId = candidato.Id, CategoriaId = unas.Id });
            await _e.Db.SaveChangesAsync();

            await ControladorCandidatos(usuario).Perfil(new PerfilCandidatoViewModel
            {
                Candidato = candidato,
                TalleresSeleccionados = new List<int> { barberia.Id }
            });

            var talleres = await _e.Db.TalleresCursados.Where(t => t.CandidatoId == candidato.Id).ToListAsync();
            Assert.Single(talleres);
            Assert.Equal(barberia.Id, talleres[0].CategoriaId);
        }

        // BTP-RN-17: un taller desactivado no se puede elegir como nuevo
        [Fact]
        public async Task Perfil_TallerInactivoNuevo_MuestraError()
        {
            var inactivo = await _e.CrearCategoriaAsync("Repostería");
            inactivo.Inactivo = true;
            await _e.Db.SaveChangesAsync();

            var usuario = await _e.CrearUsuarioAsync("luis@correo.mx");
            var candidato = await _e.CrearCandidatoAsync(usuario);
            var controlador = ControladorCandidatos(usuario);

            var resultado = await controlador.Perfil(new PerfilCandidatoViewModel
            {
                Candidato = candidato,
                TalleresSeleccionados = new List<int> { inactivo.Id }
            });

            Assert.IsType<ViewResult>(resultado);
            Assert.False(controlador.ModelState.IsValid);
            Assert.Empty(await _e.Db.TalleresCursados.ToListAsync());
        }

        public void Dispose()
        {
            _e.Dispose();

            if (Directory.Exists(_carpeta))
            {
                Directory.Delete(_carpeta, recursive: true);
            }
        }
    }
}
