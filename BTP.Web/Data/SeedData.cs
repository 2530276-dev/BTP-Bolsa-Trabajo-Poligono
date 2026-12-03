using BTP.Web.Helpers;
using BTP.Web.Models;
using BTP.Web.Services;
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
                    "No hay migraciones. En la carpeta del proyecto ejecuta: dotnet ef migrations add InicialPostgres --project BTP.Web");
            }

            // Aplica las migraciones pendientes (equivale a Update-Database).
            // Si el modelo cambió y falta crear la migración, EF avisa con un error poco claro: aquí se explica qué hacer.
            try
            {
                await contexto.Database.MigrateAsync();
            }
            catch (InvalidOperationException error) when (error.Message.Contains("PendingModelChangesWarning") || error.Message.Contains("pending changes"))
            {
                throw new InvalidOperationException(
                    "La base de datos necesita una migración nueva. En la carpeta del proyecto ejecuta: "
                    + "dotnet ef migrations add NombreDelCambio --project BTP.Web  y luego vuelve a correr la app.",
                    error);
            }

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
                // Son fijas: para agregar un taller nuevo, agrégalo en esta lista.
                contexto.Categorias.AddRange(
                    new Categoria { Nombre = "Barbería", Icono = "bi-scissors", Descripcion = "Corte de cabello, barba y arreglo personal." },
                    new Categoria { Nombre = "Uñas y belleza", Icono = "bi-brush", Descripcion = "Aplicación de uñas, manicure, pedicure y maquillaje." },
                    new Categoria { Nombre = "Velas y artesanías", Icono = "bi-fire", Descripcion = "Elaboración de velas aromáticas, jabones y artesanías." },
                    new Categoria { Nombre = "Lengua de Señas Mexicana", Icono = "bi-hand-index-thumb", Descripcion = "Atención inclusiva e interpretación en LSM." },
                    new Categoria { Nombre = "Otros oficios", Icono = "bi-stars", Descripcion = "Otros talleres y oficios del Centro." }
                );

                await contexto.SaveChangesAsync();
            }

            // 4. Datos de demostración: nunca en producción, aunque se active por error.
            //    Excepción: para presentar el proyecto en el servidor de prueba (Render) se puede
            //    permitir a propósito con "PermitirDemoEnServidor" = true. No usarlo con datos reales del Centro.
            var sembrarDemo = configuracion.GetValue<bool>("SembrarDatosDemo")
                && (!entorno.IsProduction() || configuracion.GetValue<bool>("PermitirDemoEnServidor"));

            if (sembrarDemo && !await contexto.Empresas.AnyAsync())
            {
                await SembrarDemoAsync(contexto, userManager);
            }

            // 5. Datos que agregó la Identificación de Requerimientos (IEEE 830).
            //    Corre en cada arranque y solo completa lo que falta, sin duplicar.
            await CompletarPersonaDeContactoAsync(contexto);

            if (sembrarDemo)
            {
                await SembrarDemoRequerimientosAsync(contexto, userManager, configuracion, entorno);

                // 6. Historial de postulaciones para el reporte por empresa
                await SembrarDemoContratacionesAsync(contexto, userManager);
            }
        }

        // Reporte por empresa: postulaciones de ejemplo de los últimos 4 meses
        // (personas aceptadas, en proceso, no seleccionadas y retiradas) para que el reporte
        // tenga información al presentarlo. Se cargan una sola vez.
        private static async Task SembrarDemoContratacionesAsync(ApplicationDbContext contexto, UserManager<ApplicationUser> userManager)
        {
            // Si ya existe la primera persona de este historial, ya se cargó antes
            if (await userManager.FindByEmailAsync("ana@demo.mx") != null)
            {
                return;
            }

            var vacantes = await contexto.Vacantes.ToListAsync();

            Vacante? Buscar(string titulo)
            {
                return vacantes.FirstOrDefault(v => v.Titulo == titulo);
            }

            var barbero = Buscar("Barbero o barbera");
            var ayudante = Buscar("Ayudante de barbería (fines de semana)");
            var aprendiz = Buscar("Aprendiz de barbería");
            var unas = Buscar("Aplicadora de uñas acrílicas y gel");
            var recepcion = Buscar("Recepcionista con Lengua de Señas Mexicana");

            const string passwordDemo = "Demo1234!";

            // Participantes de ejemplo (correo, nombre, teléfono, habilidades)
            var personas = new[]
            {
                ("ana@demo.mx", "Ana Karen Soto", "7754440011", "Uñas acrílicas, gel y atención a clientas"),
                ("pedro@demo.mx", "Pedro Hernández Vargas", "7754440022", "Corte clásico, fade y barba con navaja"),
                ("carmen@demo.mx", "Carmen Islas Ortiz", "7754440033", "Lengua de Señas Mexicana y atención al público"),
                ("jorge@demo.mx", "Jorge Luis Mendoza", "7754440044", "Corte de cabello y limpieza del local"),
                ("lucia@demo.mx", "Lucía Fernández Gómez", "7754440055", "Manicure, pedicure y maquillaje"),
                ("raul@demo.mx", "Raúl Cervantes Ruiz", "7754440066", "Barbería y atención a clientes")
            };

            var candidatos = new Dictionary<string, Candidato>();

            foreach (var (correo, nombre, telefono, habilidades) in personas)
            {
                var usuario = await CrearUsuarioAsync(userManager, correo, passwordDemo, nombre, Roles.Candidato);
                var candidato = await contexto.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuario.Id);

                if (candidato == null)
                {
                    candidato = new Candidato
                    {
                        UsuarioId = usuario.Id,
                        NombreCompleto = nombre,
                        Telefono = telefono,
                        Colonia = "Polígono Guadalupe",
                        Escolaridad = Escolaridad.Secundaria,
                        Habilidades = habilidades
                    };

                    contexto.Candidatos.Add(candidato);
                }

                candidatos[correo] = candidato;
            }

            await contexto.SaveChangesAsync();

            // (vacante, correo, estatus, hace cuántos días se postuló, días que tardó la empresa en responder)
            var historial = new List<(Vacante? Vacante, string Correo, EstatusPostulacion Estatus, int Hace, int Respuesta)>
            {
                (barbero, "pedro@demo.mx", EstatusPostulacion.Contratado, 120, 6),
                (barbero, "raul@demo.mx", EstatusPostulacion.NoSeleccionado, 118, 5),
                (unas, "ana@demo.mx", EstatusPostulacion.Contratado, 95, 4),
                (unas, "lucia@demo.mx", EstatusPostulacion.NoSeleccionado, 93, 7),
                (recepcion, "carmen@demo.mx", EstatusPostulacion.Contratado, 64, 8),
                (ayudante, "jorge@demo.mx", EstatusPostulacion.Contratado, 40, 5),
                (ayudante, "raul@demo.mx", EstatusPostulacion.Retirada, 38, 3),
                (aprendiz, "raul@demo.mx", EstatusPostulacion.Entrevista, 12, 4),
                (aprendiz, "lucia@demo.mx", EstatusPostulacion.Enviada, 10, 0),
                (recepcion, "lucia@demo.mx", EstatusPostulacion.EnRevision, 9, 2),
                (unas, "carmen@demo.mx", EstatusPostulacion.Enviada, 2, 0)
            };

            foreach (var (vacante, correo, estatus, hace, respuesta) in historial)
            {
                if (vacante == null)
                {
                    continue;
                }

                var candidato = candidatos[correo];

                var yaExiste = await contexto.Postulaciones
                    .AnyAsync(p => p.VacanteId == vacante.Id && p.CandidatoId == candidato.Id);

                if (yaExiste)
                {
                    continue;
                }

                var fecha = DateTime.Now.AddDays(-hace);

                contexto.Postulaciones.Add(new Postulacion
                {
                    VacanteId = vacante.Id,
                    CandidatoId = candidato.Id,
                    Mensaje = "Terminé el taller en el Centro Polígono Guadalupe y me interesa la vacante.",
                    Estatus = estatus,
                    FechaPostulacion = fecha,
                    FechaActualizacion = fecha.AddDays(respuesta)
                });
            }

            await contexto.SaveChangesAsync();
        }

        // BTP-RN-02: las empresas registradas antes de este campo usan el nombre de la cuenta como contacto
        private static async Task CompletarPersonaDeContactoAsync(ApplicationDbContext contexto)
        {
            var sinContacto = await contexto.Empresas
                .Include(e => e.Usuario)
                .Where(e => e.PersonaContacto == "")
                .ToListAsync();

            foreach (var empresa in sinContacto)
            {
                empresa.PersonaContacto = empresa.Usuario?.NombreCompleto ?? "Por actualizar";
            }

            if (sinContacto.Count > 0)
            {
                await contexto.SaveChangesAsync();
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
                PersonaContacto = "Luis Hernández",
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
                PersonaContacto = "Karla Olvera",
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
                PersonaContacto = "Martín Castillo",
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

        // Datos de ejemplo de la Identificación de Requerimientos (IEEE 830):
        // talleres cursados, disponibilidad, privacidad, constancias, portafolio y ofertas nuevas.
        // Se puede correr muchas veces: solo agrega lo que no existe.
        private static async Task SembrarDemoRequerimientosAsync(
            ApplicationDbContext contexto,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuracion,
            IHostEnvironment entorno)
        {
            // Solo si ya están los datos de demostración básicos
            if (!await contexto.Empresas.AnyAsync())
            {
                return;
            }

            const string passwordDemo = "Demo1234!";
            var talleres = await contexto.Categorias.ToDictionaryAsync(c => c.Nombre, c => c.Id);

            // BTP-RN-05: María Fernanda (candidato@demo.mx) cursó uñas y Lengua de Señas
            var maria = await ParticipanteDemoAsync(contexto, "candidato@demo.mx");

            if (maria != null && !await contexto.TalleresCursados.AnyAsync(t => t.CandidatoId == maria.Id))
            {
                maria.Disponibilidad = Horario.Manana | Horario.Tarde;
                maria.MostrarPerfilANegocios = true;
                maria.MostrarTelefono = true;
                AgregarTalleres(contexto, maria.Id, talleres, "Uñas y belleza", "Lengua de Señas Mexicana");
                await contexto.SaveChangesAsync();
            }

            // Participante visible para los negocios: barbería, fines de semana
            var jose = await ParticipanteDemoAsync(contexto, "jose@demo.mx");

            if (jose == null)
            {
                var usuario = await CrearUsuarioAsync(userManager, "jose@demo.mx", passwordDemo, "José Ángel Ramírez", Roles.Candidato);

                jose = new Candidato
                {
                    UsuarioId = usuario.Id,
                    NombreCompleto = "José Ángel Ramírez",
                    Telefono = "7752223344",
                    Colonia = "Polígono Guadalupe",
                    FechaNacimiento = new DateTime(1999, 9, 3),
                    Escolaridad = Escolaridad.Secundaria,
                    ExperienciaLaboral = "Terminé el taller de barbería del Centro. Corto el cabello a vecinos los fines de semana.",
                    Habilidades = "Corte clásico, fade, arreglo de barba, navaja",
                    Disponibilidad = Horario.Tarde | Horario.FinesDeSemana,
                    MostrarPerfilANegocios = true,
                    MostrarCorreo = true
                };

                contexto.Candidatos.Add(jose);
                await contexto.SaveChangesAsync();

                AgregarTalleres(contexto, jose.Id, talleres, "Barbería");
                await contexto.SaveChangesAsync();
            }

            // Participante con perfil privado: no aparece en el buscador de negocios
            var daniela = await ParticipanteDemoAsync(contexto, "daniela@demo.mx");

            if (daniela == null)
            {
                var usuario = await CrearUsuarioAsync(userManager, "daniela@demo.mx", passwordDemo, "Daniela Cruz Mendoza", Roles.Candidato);

                daniela = new Candidato
                {
                    UsuarioId = usuario.Id,
                    NombreCompleto = "Daniela Cruz Mendoza",
                    Telefono = "7753334455",
                    Colonia = "Jardines del Sur",
                    Escolaridad = Escolaridad.Preparatoria,
                    ExperienciaLaboral = "Taller de velas aromáticas y taller básico de Lengua de Señas Mexicana.",
                    Habilidades = "Velas de soya, aromas, empaque, ventas en tianguis",
                    Disponibilidad = Horario.Manana,
                    MostrarPerfilANegocios = false
                };

                contexto.Candidatos.Add(daniela);
                await contexto.SaveChangesAsync();

                AgregarTalleres(contexto, daniela.Id, talleres, "Velas y artesanías", "Lengua de Señas Mexicana");
                await contexto.SaveChangesAsync();
            }

            // BTP-RN-08 / BTP-RN-10: horario y habilidades en las vacantes de ejemplo, y una vacante de aprendiz
            var horariosDemo = new Dictionary<string, (Horario Horario, string Habilidades)>
            {
                ["Barbero o barbera"] = (Horario.Manana | Horario.Tarde, "Corte clásico, fade, arreglo de barba"),
                ["Ayudante de barbería (fines de semana)"] = (Horario.FinesDeSemana, "Limpieza, atención a clientes"),
                ["Aplicadora de uñas acrílicas y gel"] = (Horario.Tarde, "Uñas acrílicas, gel, diseño de uñas"),
                ["Recepcionista con Lengua de Señas Mexicana"] = (Horario.Manana, "Lengua de Señas Mexicana, agenda de citas"),
                ["Elaboración de velas aromáticas por pedido"] = (Horario.Manana | Horario.Tarde, "Velas de soya, aromas, empaque")
            };

            var vacantesSinHorario = await contexto.Vacantes
                .Where(v => v.Horario == Horario.Ninguno)
                .ToListAsync();

            foreach (var vacante in vacantesSinHorario.Where(v => horariosDemo.ContainsKey(v.Titulo)))
            {
                vacante.Horario = horariosDemo[vacante.Titulo].Horario;
                vacante.HabilidadesSolicitadas ??= horariosDemo[vacante.Titulo].Habilidades;
            }

            var barberia = await contexto.Empresas.FirstOrDefaultAsync(e => e.NombreComercial == "Barbería Don Chuy");

            if (barberia != null
                && talleres.TryGetValue("Barbería", out var tallerBarberia)
                && !await contexto.Vacantes.AnyAsync(v => v.TipoPuesto == TipoPuesto.Aprendiz))
            {
                contexto.Vacantes.Add(new Vacante
                {
                    EmpresaId = barberia.Id,
                    CategoriaId = tallerBarberia,
                    Titulo = "Aprendiz de barbería",
                    Descripcion = "Aprende el oficio junto a nuestros barberos: lavado, cortes sencillos y arreglo de barba con supervisión.",
                    Requisitos = "Haber tomado el taller de barbería del Centro o tener muchas ganas de aprender.",
                    Prestaciones = "Apoyo económico semanal y herramienta para practicar.",
                    SalarioMinimo = 2000,
                    TipoPuesto = TipoPuesto.Aprendiz,
                    HabilidadesSolicitadas = "Ganas de aprender, puntualidad",
                    Horario = Horario.Tarde | Horario.FinesDeSemana,
                    Jornada = TipoJornada.MedioTiempo,
                    Modalidad = Modalidad.Presencial,
                    Ubicacion = "Col. Centro, Tulancingo",
                    Plazas = 2,
                    Estatus = EstatusVacante.Publicada,
                    FechaPublicacion = DateTime.Now.AddDays(-1),
                    FechaCierre = DateTime.Today.AddDays(30)
                });
            }

            await contexto.SaveChangesAsync();

            // BTP-RN-06 / BTP-RN-07: constancias y fotos de ejemplo (archivos en Data/Demo)
            var carpetaDemo = Path.Combine(entorno.ContentRootPath, "Data", "Demo");
            var almacen = AlmacenArchivos.Crear(configuracion, contexto, entorno.ContentRootPath);

            if (!Directory.Exists(carpetaDemo))
            {
                return;
            }

            if (maria != null && !await contexto.Constancias.AnyAsync(c => c.CandidatoId == maria.Id))
            {
                await AgregarConstanciaAsync(contexto, almacen, carpetaDemo, maria.Id, talleres, "Uñas y belleza", "constancia-unas.pdf", EstatusConstancia.Verificada);
                await AgregarConstanciaAsync(contexto, almacen, carpetaDemo, maria.Id, talleres, "Lengua de Señas Mexicana", "constancia-lsm.pdf", EstatusConstancia.Pendiente);
                await AgregarFotoAsync(contexto, almacen, carpetaDemo, maria.Id, "foto-unas-1.png", "Uñas acrílicas con diseño floral");
                await AgregarFotoAsync(contexto, almacen, carpetaDemo, maria.Id, "foto-unas-2.png", "Muestrario de colores en gel");
                await contexto.SaveChangesAsync();
            }

            if (!await contexto.Constancias.AnyAsync(c => c.CandidatoId == jose.Id))
            {
                await AgregarConstanciaAsync(contexto, almacen, carpetaDemo, jose.Id, talleres, "Barbería", "constancia-barberia.pdf", EstatusConstancia.Pendiente);
                await AgregarFotoAsync(contexto, almacen, carpetaDemo, jose.Id, "foto-barberia-1.png", "Corte fade con navaja");
                await AgregarFotoAsync(contexto, almacen, carpetaDemo, jose.Id, "foto-barberia-2.png", "Estación de trabajo lista");
                await contexto.SaveChangesAsync();
            }
        }

        // Copia un archivo de ejemplo al almacén (carpeta privada o base de datos) con un nombre nuevo
        private static async Task<string?> CopiarDemoAsync(IAlmacenArchivos almacen, string carpetaDemo, string carpeta, string archivo)
        {
            var origen = Path.Combine(carpetaDemo, archivo);

            if (!File.Exists(origen))
            {
                return null;
            }

            var contenido = await File.ReadAllBytesAsync(origen);
            return await almacen.GuardarAsync(carpeta, contenido, Path.GetExtension(archivo));
        }

        private static async Task AgregarConstanciaAsync(
            ApplicationDbContext contexto,
            IAlmacenArchivos almacen,
            string carpetaDemo,
            int candidatoId,
            Dictionary<string, int> talleres,
            string taller,
            string archivo,
            EstatusConstancia estatus)
        {
            var nombre = await CopiarDemoAsync(almacen, carpetaDemo, AlmacenArchivos.Constancias, archivo);

            if (nombre == null || !talleres.TryGetValue(taller, out var tallerId))
            {
                return;
            }

            contexto.Constancias.Add(new Constancia
            {
                CandidatoId = candidatoId,
                CategoriaId = tallerId,
                ArchivoRuta = nombre,
                NombreOriginal = archivo,
                TipoContenido = "application/pdf",
                TamanioBytes = new FileInfo(Path.Combine(carpetaDemo, archivo)).Length,
                FechaSubida = DateTime.Now.AddDays(-3),
                Estatus = estatus,
                FechaRevision = estatus == EstatusConstancia.Pendiente ? null : DateTime.Now.AddDays(-1)
            });
        }

        private static async Task AgregarFotoAsync(
            ApplicationDbContext contexto,
            IAlmacenArchivos almacen,
            string carpetaDemo,
            int candidatoId,
            string archivo,
            string descripcion)
        {
            var nombre = await CopiarDemoAsync(almacen, carpetaDemo, AlmacenArchivos.Portafolio, archivo);

            if (nombre == null)
            {
                return;
            }

            contexto.FotosPortafolio.Add(new FotoPortafolio
            {
                CandidatoId = candidatoId,
                ArchivoRuta = nombre,
                TipoContenido = "image/png",
                TamanioBytes = new FileInfo(Path.Combine(carpetaDemo, archivo)).Length,
                Descripcion = descripcion,
                FechaSubida = DateTime.Now.AddDays(-2)
            });
        }

        private static async Task<Candidato?> ParticipanteDemoAsync(ApplicationDbContext contexto, string correo)
        {
            var usuario = await contexto.Users.FirstOrDefaultAsync(u => u.Email == correo);

            return usuario == null
                ? null
                : await contexto.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuario.Id);
        }

        private static void AgregarTalleres(ApplicationDbContext contexto, int candidatoId, Dictionary<string, int> talleres, params string[] nombres)
        {
            foreach (var nombre in nombres)
            {
                if (talleres.TryGetValue(nombre, out var tallerId))
                {
                    contexto.TalleresCursados.Add(new TallerCursado
                    {
                        CandidatoId = candidatoId,
                        CategoriaId = tallerId
                    });
                }
            }
        }
    }
}
