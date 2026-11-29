using System.Security.Claims;
using BTP.Web.Data;
using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BTP.Tests.Apoyo
{
    // Prepara una base de datos en memoria (una nueva por cada prueba),
    // Identity, un correo falso y datos de ejemplo.
    public class Escenario : IDisposable
    {
        private readonly ServiceProvider _proveedor;
        private readonly IServiceScope _alcance;

        public ApplicationDbContext Db { get; }
        public UserManager<ApplicationUser> Usuarios { get; }
        public CorreoFalso Correo { get; } = new();

        public Escenario()
        {
            var servicios = new ServiceCollection();
            var nombreBase = "BTP_Pruebas_" + Guid.NewGuid();

            servicios.AddLogging();
            servicios.AddDbContext<ApplicationDbContext>(opciones => opciones.UseInMemoryDatabase(nombreBase));
            servicios
                .AddIdentityCore<ApplicationUser>(opciones =>
                {
                    // La misma configuración que Program.cs (BTP-RNN-01: 3 intentos, 10 minutos)
                    Seguridad.ConfigurarIdentity(opciones);

                    // Las cuentas de prueba usan contraseñas sencillas
                    opciones.Password.RequireNonAlphanumeric = false;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            _proveedor = servicios.BuildServiceProvider();
            _alcance = _proveedor.CreateScope();

            Db = _alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Usuarios = _alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        }

        // ----- Datos de ejemplo -----

        public async Task<ApplicationUser> CrearUsuarioAsync(string correo, string nombre = "Usuario de prueba", DateTime? fechaRegistro = null)
        {
            var usuario = new ApplicationUser
            {
                UserName = correo,
                Email = correo,
                NombreCompleto = nombre,
                FechaRegistro = fechaRegistro ?? DateTime.Now
            };

            var resultado = await Usuarios.CreateAsync(usuario, "Prueba2026");
            Assert.True(resultado.Succeeded, string.Join(", ", resultado.Errors.Select(e => e.Description)));

            return usuario;
        }

        public async Task AsignarRolAsync(ApplicationUser usuario, string rol)
        {
            var roles = _alcance.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roles.RoleExistsAsync(rol))
            {
                await roles.CreateAsync(new IdentityRole(rol));
            }

            await Usuarios.AddToRoleAsync(usuario, rol);
        }

        public async Task<Categoria> CrearCategoriaAsync(string nombre = "Barbería")
        {
            var categoria = new Categoria { Nombre = nombre, Icono = "bi-scissors" };
            Db.Categorias.Add(categoria);
            await Db.SaveChangesAsync();
            return categoria;
        }

        public async Task<Empresa> CrearEmpresaAsync(ApplicationUser usuario, EstatusEmpresa estatus = EstatusEmpresa.Aprobada, string nombre = "Barbería Don Chuy")
        {
            var empresa = new Empresa
            {
                UsuarioId = usuario.Id,
                NombreComercial = nombre,
                Giro = "Barbería",
                PersonaContacto = "Luis Hernández",
                Telefono = "7751234567",
                CorreoContacto = $"contacto@{Guid.NewGuid():N}.mx",
                Direccion = "Calle Hidalgo 120, Tulancingo",
                Estatus = estatus
            };

            Db.Empresas.Add(empresa);
            await Db.SaveChangesAsync();
            return empresa;
        }

        public async Task<Vacante> CrearVacanteAsync(
            Empresa empresa,
            Categoria categoria,
            string titulo = "Barbero o barbera",
            EstatusVacante estatus = EstatusVacante.Publicada,
            DateTime? fechaCierre = null,
            Modalidad modalidad = Modalidad.Presencial)
        {
            var vacante = new Vacante
            {
                EmpresaId = empresa.Id,
                CategoriaId = categoria.Id,
                Titulo = titulo,
                Descripcion = "Cortes de cabello y arreglo de barba.",
                Requisitos = "Taller de barbería.",
                Ubicacion = "Tulancingo",
                Modalidad = modalidad,
                Estatus = estatus,
                FechaCierre = fechaCierre
            };

            Db.Vacantes.Add(vacante);
            await Db.SaveChangesAsync();
            return vacante;
        }

        public async Task<Candidato> CrearCandidatoAsync(ApplicationUser usuario)
        {
            var candidato = new Candidato
            {
                UsuarioId = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Telefono = "7751112233",
                Colonia = "Polígono Guadalupe"
            };

            Db.Candidatos.Add(candidato);
            await Db.SaveChangesAsync();
            return candidato;
        }

        // ----- Configuración de controladores -----

        // Simula que "usuario" inició sesión con los roles indicados
        public T Preparar<T>(T controlador, ApplicationUser? usuario, params string[] roles) where T : Controller
        {
            var reclamaciones = new List<Claim>();

            if (usuario != null)
            {
                reclamaciones.Add(new Claim(ClaimTypes.NameIdentifier, usuario.Id));
                reclamaciones.Add(new Claim(ClaimTypes.Name, usuario.Email!));
                reclamaciones.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
            }

            var identidad = usuario == null
                ? new ClaimsIdentity()
                : new ClaimsIdentity(reclamaciones, "Prueba");

            var contextoHttp = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identidad)
            };

            controlador.ControllerContext = new ControllerContext { HttpContext = contextoHttp };
            controlador.TempData = new TempDataDictionary(contextoHttp, new TempDataFalso());
            controlador.Url = new UrlFalsa();

            return controlador;
        }

        public void Dispose()
        {
            _alcance.Dispose();
            _proveedor.Dispose();
        }
    }
}
