using BTP.Web.Helpers;
using BTP.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Data
{
    // Crea la base de datos (si hace falta), los roles, el administrador,
    // las categorías y, opcionalmente, datos de demostración.
    public static class SeedData
    {
        public static async Task InicializarAsync(IServiceProvider servicios)
        {
            using var scope = servicios.CreateScope();
            var proveedor = scope.ServiceProvider;

            var contexto = proveedor.GetRequiredService<ApplicationDbContext>();
            var configuracion = proveedor.GetRequiredService<IConfiguration>();
            var entorno = proveedor.GetRequiredService<IHostEnvironment>();
            var userManager = proveedor.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = proveedor.GetRequiredService<RoleManager<IdentityRole>>();

            // Si todavía no se creó la migración, avisa con un mensaje claro
            if (!contexto.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "No hay migraciones. Abre la Consola del Administrador de paquetes y ejecuta: Add-Migration Inicial");
            }

            // Aplica las migraciones pendientes (equivale a Update-Database)
            await contexto.Database.MigrateAsync();

            // 1. Roles
            foreach (var rol in Roles.Todos)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Usuario administrador (datos en appsettings.json)
            var correoAdmin = configuracion["Administrador:Correo"] ?? "admin@btp.mx";
            var passwordAdmin = configuracion["Administrador:Password"] ?? "Admin1234!";

            // En el servidor real no se permite la contraseña de ejemplo
            if (entorno.IsProduction() && (string.IsNullOrWhiteSpace(passwordAdmin) || passwordAdmin == "Admin1234" || passwordAdmin == "Admin1234!"))
            {
                throw new InvalidOperationException(
                    "En producción configura una contraseña segura en 'Administrador:Password' (ver DESPLIEGUE.md).");
            }

            await CrearUsuarioAsync(userManager, correoAdmin, passwordAdmin,
                "Administración Centro Polígono Guadalupe", Roles.Administrador);

            // 3. Categorías
            if (!await contexto.Categorias.AnyAsync())
            {
                // Categorías basadas en los talleres que imparte el Centro.
                // Se pueden agregar más desde el panel: Administración > Categorías.
                contexto.Categorias.AddRange(
                    new Categoria { Nombre = "Barbería", Icono = "bi-scissors", Descripcion = "Corte de cabello, barba y arreglo personal." },
                    new Categoria { Nombre = "Uñas y belleza", Icono = "bi-brush", Descripcion = "Aplicación de uñas, manicure, pedicure y maquillaje." },
                    new Categoria { Nombre = "Velas y artesanías", Icono = "bi-fire", Descripcion = "Elaboración de velas aromáticas, jabones y artesanías." },
                    new Categoria { Nombre = "Lengua de Señas Mexicana", Icono = "bi-hand-index-thumb", Descripcion = "Atención inclusiva e interpretación en LSM." },
                    new Categoria { Nombre = "Otros oficios", Icono = "bi-stars", Descripcion = "Otros talleres y oficios del Centro." }
                );

                await contexto.SaveChangesAsync();
            }

            // 4. Datos de demostración: nunca en producción, aunque se active por error
            var sembrarDemo = configuracion.GetValue<bool>("SembrarDatosDemo") && !entorno.IsProduction();

            if (sembrarDemo && !await contexto.Empresas.AnyAsync())
            {
                await SembrarDemoAsync(contexto, userManager);
            }
        }

        private static async Task<ApplicationUser> CrearUsuarioAsync(
            UserManager<ApplicationUser> userManager,
            string correo,
            string password,
            string nombre,
            string rol)
        {
            var usuario = await userManager.FindByEmailAsync(correo);

            if (usuario == null)
            {
                usuario = new ApplicationUser
                {
                    UserName = correo,
                    Email = correo,
                    EmailConfirmed = true,
                    NombreCompleto = nombre
                };

                var resultado = await userManager.CreateAsync(usuario, password);

                if (!resultado.Succeeded)
                {
                    var errores = string.Join("; ", resultado.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"No se pudo crear el usuario {correo}: {errores}");
                }
            }

            if (!await userManager.IsInRoleAsync(usuario, rol))
            {
                await userManager.AddToRoleAsync(usuario, rol);
            }

            return usuario;
        }

        private static async Task SembrarDemoAsync(ApplicationDbContext contexto, UserManager<ApplicationUser> userManager)
        {
            const string passwordDemo = "Demo1234!";

            var categorias = await contexto.Categorias.ToDictionaryAsync(c => c.Nombre, c => c.Id);

            // Empresas (nombres ficticios para la demostración)
            var usuarioBarberia = await CrearUsuarioAsync(userManager, "empresa@demo.mx", passwordDemo, "Luis Hernández", Roles.Empresa);
            var usuarioUnas = await CrearUsuarioAsync(userManager, "unas@demo.mx", passwordDemo, "Karla Olvera", Roles.Empresa);
            var usuarioVelas = await CrearUsuarioAsync(userManager, "velas@demo.mx", passwordDemo, "Martín Castillo", Roles.Empresa);

            var barberia = new Empresa
            {
                UsuarioId = usuarioBarberia.Id,
                NombreComercial = "Barbería Don Chuy",
                Giro = "Barbería",
                Telefono = "7751234567",
                CorreoContacto = "contacto@barberiadonchuy.mx",
                Direccion = "Calle Hidalgo 120, Col. Centro, Tulancingo, Hgo.",
                Descripcion = "Barbería familiar con dos sucursales en Tulancingo. Buscamos personas que hayan tomado el taller de barbería.",
                Estatus = EstatusEmpresa.Aprobada,
                FechaRegistro = DateTime.Now.AddDays(-40)
            };

            var unas = new Empresa
            {
                UsuarioId = usuarioUnas.Id,
                NombreComercial = "Karla Nails Studio",
                Giro = "Uñas y belleza",
                Telefono = "7757654321",
                CorreoContacto = "citas@karlanails.mx",
                Direccion = "Av. 21 de Marzo 45, Polígono Guadalupe, Tulancingo, Hgo.",
                Descripcion = "Estudio de uñas y belleza. Damos oportunidad a egresadas de los talleres del Centro.",
                Estatus = EstatusEmpresa.Aprobada,
                FechaRegistro = DateTime.Now.AddDays(-25)
            };

            var velas = new Empresa
            {
                UsuarioId = usuarioVelas.Id,
                NombreComercial = "Velas Luz de Tulancingo",
                Giro = "Velas y artesanías",
                Telefono = "7759876543",
                CorreoContacto = "ventas@velasluz.mx",
                Direccion = "Calle Morelos 18, Tulancingo, Hgo.",
                Descripcion = "Taller de velas aromáticas y decorativas que vende en tianguis y por pedido.",
                Estatus = EstatusEmpresa.Pendiente,
                FechaRegistro = DateTime.Now.AddDays(-2)
            };

            contexto.Empresas.AddRange(barberia, unas, velas);
            await contexto.SaveChangesAsync();

            // Vacantes
            var vacantes = new List<Vacante>
            {
                new Vacante
                {
                    EmpresaId = barberia.Id,
                    CategoriaId = categorias["Barbería"],
                    Titulo = "Barbero o barbera",
                    Descripcion = "Cortes de cabello clásicos y modernos, arreglo de barba y atención a clientes.",
                    Requisitos = "Haber tomado el taller de barbería o tener experiencia. Traer herramienta propia (deseable).",
                    Prestaciones = "Sueldo base más comisión por servicio y propinas.",
                    SalarioMinimo = 7000,
                    SalarioMaximo = 11000,
                    Jornada = TipoJornada.TiempoCompleto,
                    Modalidad = Modalidad.Presencial,
                    Ubicacion = "Col. Centro, Tulancingo",
                    Plazas = 2,
                    Estatus = EstatusVacante.Publicada,
                    FechaPublicacion = DateTime.Now.AddDays(-10),
                    FechaCierre = DateTime.Today.AddDays(30)
                },
                new Vacante
                {
                    EmpresaId = barberia.Id,
                    CategoriaId = categorias["Barbería"],
                    Titulo = "Ayudante de barbería (fines de semana)",
                    Descripcion = "Apoyo con lavado de cabello, limpieza de estaciones y recepción de clientes.",
                    Requisitos = "Ganas de aprender el oficio. No se requiere experiencia.",
                    SalarioMinimo = 2500,
                    Jornada = TipoJornada.FinDeSemana,
                    Modalidad = Modalidad.Presencial,
                    Ubicacion = "Col. Centro, Tulancingo",
                    Plazas = 1,
                    Estatus = EstatusVacante.Publicada,
                    FechaPublicacion = DateTime.Now.AddDays(-4)
                },
                new Vacante
                {
                    EmpresaId = unas.Id,
                    CategoriaId = categorias["Uñas y belleza"],
                    Titulo = "Aplicadora de uñas acrílicas y gel",
                    Descripcion = "Aplicación de uñas acrílicas, gel y diseños; manicure y pedicure.",
                    Requisitos = "Taller de aplicación de uñas o experiencia comprobable. Se pide mostrar fotos de trabajos.",
                    Prestaciones = "Porcentaje por servicio, material incluido y capacitación en técnicas nuevas.",
                    SalarioMinimo = 6000,
                    SalarioMaximo = 10000,
                    Jornada = TipoJornada.MedioTiempo,
                    Modalidad = Modalidad.Presencial,
                    Ubicacion = "Polígono Guadalupe, Tulancingo",
                    Plazas = 2,
                    Estatus = EstatusVacante.Publicada,
                    FechaPublicacion = DateTime.Now.AddDays(-7),
                    FechaCierre = DateTime.Today.AddDays(45)
                },
                new Vacante
                {
                    EmpresaId = unas.Id,
                    CategoriaId = categorias["Lengua de Señas Mexicana"],
                    Titulo = "Recepcionista con Lengua de Señas Mexicana",
                    Descripcion = "Agendar citas y atender a clientas, incluyendo personas sordas, en Lengua de Señas Mexicana.",
                    Requisitos = "Taller de Lengua de Señas Mexicana (nivel básico o intermedio). Buena atención al cliente.",
                    SalarioMinimo = 6500,
                    SalarioMaximo = 7500,
                    Jornada = TipoJornada.MedioTiempo,
                    Modalidad = Modalidad.Presencial,
                    Ubicacion = "Polígono Guadalupe, Tulancingo",
                    Plazas = 1,
                    Estatus = EstatusVacante.Publicada,
                    FechaPublicacion = DateTime.Now.AddDays(-2)
                },
                new Vacante
                {
                    EmpresaId = velas.Id,
                    CategoriaId = categorias["Velas y artesanías"],
                    Titulo = "Elaboración de velas aromáticas por pedido",
                    Descripcion = "Producir velas aromáticas y decorativas para venta en tianguis y pedidos de temporada.",
                    Requisitos = "Haber tomado el taller de velas. Se puede trabajar desde casa.",
                    SalarioMinimo = 3000,
                    Jornada = TipoJornada.PorHoras,
                    Modalidad = Modalidad.Remoto,
                    Ubicacion = "Tulancingo, Hgo.",
                    Plazas = 3,
                    Estatus = EstatusVacante.EnRevision,
                    FechaPublicacion = DateTime.Now.AddDays(-1)
                }
            };

            contexto.Vacantes.AddRange(vacantes);
            await contexto.SaveChangesAsync();

            // Candidato de demostración con una postulación
            var usuarioCandidato = await CrearUsuarioAsync(userManager, "candidato@demo.mx", passwordDemo, "María Fernanda López", Roles.Candidato);

            var candidato = new Candidato
            {
                UsuarioId = usuarioCandidato.Id,
                NombreCompleto = "María Fernanda López",
                Telefono = "7751112233",
                Colonia = "Polígono Guadalupe",
                FechaNacimiento = new DateTime(2001, 5, 14),
                Escolaridad = Escolaridad.Preparatoria,
                ExperienciaLaboral = "Taller de aplicación de uñas en el Centro Polígono Guadalupe. 6 meses atendiendo clientas en casa.",
                Habilidades = "Uñas acrílicas, gel, diseño de uñas, atención a clientes"
            };

            contexto.Candidatos.Add(candidato);
            await contexto.SaveChangesAsync();

            contexto.Postulaciones.Add(new Postulacion
            {
                VacanteId = vacantes[2].Id,
                CandidatoId = candidato.Id,
                Mensaje = "Terminé el taller de uñas del Centro y vivo cerca. Puedo mostrar fotos de mis trabajos.",
                Estatus = EstatusPostulacion.EnRevision,
                FechaPostulacion = DateTime.Now.AddDays(-1),
                FechaActualizacion = DateTime.Now.AddDays(-1)
            });

            await contexto.SaveChangesAsync();
        }
    }
}
