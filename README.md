# BTP · Bolsa de Trabajo Polígono

Aplicación web para el **Centro de Desarrollo Comunitario Polígono Guadalupe** (Tulancingo, Hgo.).
Conecta a las personas que terminan los talleres del Centro (barbería, aplicación de uñas, velas, Lengua de Señas Mexicana y otros) con empresas de la zona validadas por el Centro.

**Integrantes:** Josué Joel Macías Ortega · Angeles Abygail Méndez Aguirre
**Universidad Politécnica de Tulancingo** · Tecnologías de la Información e Innovación Digital

## Stack tecnológico

| Capa | Tecnología |
|---|---|
| Lenguaje | C# (.NET 10) |
| Framework web | ASP.NET Core MVC (aplicación monolítica) |
| Base de datos | SQL Server (LocalDB en desarrollo) |
| Acceso a datos | Entity Framework Core 10 con migraciones |
| Autenticación | ASP.NET Core Identity con roles + **inicio de sesión con Google** (OAuth 2.0) |
| Correo | SMTP con **Mailtrap** (pruebas) o Gmail (`System.Net.Mail`) |
| Interfaz | Razor, Bootstrap 6 alfa, Bootstrap Icons |
| Servidor | Kestrel (incluido en ASP.NET Core) |

## Cómo cumple los requisitos de la actividad

| Requisito | Dónde está |
|---|---|
| Aplicación monolítica | Un solo proyecto (`BTP.Web`) con vistas, lógica y acceso a datos |
| Autenticación de terceros (Google) | Botón *Continuar con Google* en *Iniciar sesión* y *Crear cuenta* (`CuentaController.LoginExterno` / `CallbackExterno`) |
| Servicio de correo | `Services/ServicioCorreoSmtp.cs`: bienvenida, recuperación de contraseña, nueva postulación, cambio de estatus, empresa aprobada/rechazada, vacante publicada/rechazada |
| Personalización acorde al contexto | Colores, textos, categorías y datos de ejemplo basados en los talleres del Centro |
| Diseño limpio y flujo lógico | Registro → perfil → postulación → seguimiento; empresa → validación → vacante → revisión → publicación |
| Comodines de captura | Máscaras visibles: `6` = número, `X` = letra o número. Teléfono `666-666-6666`, RFC `XXXX666666XXX`, fechas `DD/MM/AAAA`; nombres solo letras y direcciones alfanuméricas. Se filtran al escribir y se validan en el servidor (`Helpers/Comodines.cs`) |

## Módulos

| Módulo | Quién lo usa | Qué hace |
|---|---|---|
| Cuentas | Todos | Registro con correo o Google, inicio de sesión, recuperación de contraseña por correo |
| Vacantes y búsqueda | Público / Empresa | Buscar con filtros y paginación. La empresa crea, edita, cierra, reabre y elimina sus vacantes |
| Postulaciones | Candidato / Empresa | El candidato se postula y ve su estatus. La empresa revisa perfil y CV y cambia el estatus; el candidato recibe un correo |
| Empresas | Empresa / Público | Registro de datos de la empresa. Directorio público de empresas aprobadas |
| Panel de administración | Administrador | Valida empresas, modera vacantes, CRUD de categorías, bloqueo de usuarios y **reporte mensual** (indicadores vs mes anterior, gráfica por día, bitácora, exportar a Excel/PDF) |

## Cómo ejecutarlo

Requisitos: **.NET 10 SDK** y **SQL Server LocalDB** (`sqllocaldb info` debe mostrar `MSSQLLocalDB`).

```powershell
cd BTP.Web
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet restore
dotnet ef database update
dotnet run
```

Abre **http://localhost:5231**. Al iniciar, la app crea los roles, el administrador, las categorías y los datos de demostración.

> Si la carpeta `Migrations` no existe todavía, antes de `database update` ejecuta `dotnet ef migrations add Inicial`.

## Configurar Google y el correo (secretos)

Las claves **nunca se suben a GitHub**. Se guardan con *user-secrets*, que las deja fuera de la carpeta del proyecto.
Sin estas claves la app funciona igual: el botón de Google no aparece y los correos se guardan como HTML en `ArchivosPrivados/correos` para revisarlos.

### 1. Inicio de sesión con Google

1. Entra a **console.cloud.google.com** y crea un proyecto llamado `BTP`.
2. Configura la **pantalla de consentimiento de OAuth** (tipo *Externo*, nombre de la app y correo de soporte).
   Mientras la app esté en modo *Prueba*, agrega como **usuarios de prueba** los correos del equipo y del profesor.
3. En **Credenciales** (o *Clientes*), crea un **ID de cliente de OAuth** de tipo **Aplicación web** con:
   - Orígenes de JavaScript autorizados: `http://localhost:5231`
   - URI de redireccionamiento autorizados: `http://localhost:5231/signin-google`
4. Copia el ID y el secreto y guárdalos (dentro de `BTP.Web`):
   ```powershell
   dotnet user-secrets set "Autenticacion:Google:ClientId" "TU_CLIENT_ID.apps.googleusercontent.com"
   dotnet user-secrets set "Autenticacion:Google:ClientSecret" "TU_CLIENT_SECRET"
   ```

### 2. Servicio de correo con Mailtrap (el de la guía de la materia)

Mailtrap atrapa todos los correos que envía la app y los muestra en su bandeja, sin mandarlos a nadie.
Así se pueden ver incluso los correos de las cuentas de prueba `@demo.mx`.

1. Crea una cuenta gratis en **mailtrap.io**.
2. Entra a **Sandboxes** (o *Email Testing → Inboxes*), abre tu bandeja y ve a la pestaña **Integration → SMTP**.
3. Copia el **Username** y el **Password** y guárdalos (dentro de `BTP.Web`):
   ```powershell
   dotnet user-secrets set "Correo:Habilitado" "true"
   dotnet user-secrets set "Correo:Usuario" "TU_USERNAME_DE_MAILTRAP"
   dotnet user-secrets set "Correo:Password" "TU_PASSWORD_DE_MAILTRAP"
   ```
   El servidor (`sandbox.smtp.mailtrap.io`) y el puerto (`2525`) ya vienen en `appsettings.json`.
4. Reinicia con `dotnet run`, regístrate o usa *¿Olvidaste tu contraseña?* y revisa la bandeja de Mailtrap.

**Opción: correos reales con Gmail.** Activa la verificación en 2 pasos, crea una *contraseña de aplicación* en *Seguridad → Contraseñas de aplicaciones* y usa:
```powershell
dotnet user-secrets set "Correo:Servidor" "smtp.gmail.com"
dotnet user-secrets set "Correo:Puerto" "587"
dotnet user-secrets set "Correo:Usuario" "tucuenta@gmail.com"
dotnet user-secrets set "Correo:Password" "abcd efgh ijkl mnop"
dotnet user-secrets set "Correo:Remitente" "tucuenta@gmail.com"
```

## Usuarios de prueba

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | admin@btp.mx | Admin1234! |
| Empresa (aprobada) · Barbería Don Chuy | empresa@demo.mx | Demo1234! |
| Empresa (aprobada) · Karla Nails Studio | unas@demo.mx | Demo1234! |
| Empresa (pendiente) · Velas Luz de Tulancingo | velas@demo.mx | Demo1234! |
| Candidato | candidato@demo.mx | Demo1234! |

Los correos `@demo.mx` no existen, pero con Mailtrap sus avisos sí se ven en la bandeja de Mailtrap.

## Flujo para la demostración

1. **Crear cuenta → Continuar con Google** → elegir *Busco empleo* → el correo de bienvenida aparece en Mailtrap.
2. Completar el perfil, subir un CV en PDF y postularse a *Barbero o barbera*.
3. Entrar como **empresa@demo.mx** → *Mis vacantes* → *Postulantes* → *Revisar* → cambiar a **Entrevista** con un comentario → el correo al candidato aparece en Mailtrap.
4. Entrar como **admin@btp.mx** → *Empresas* → aprobar *Velas Luz de Tulancingo*, y en *Vacantes* publicar la que está en revisión.
5. Cerrar sesión → *¿Olvidaste tu contraseña?* → abrir el enlace del correo y crear una nueva.

## Pruebas

El proyecto `BTP.Tests` tiene **129 pruebas automatizadas** (xUnit) de modelos, validaciones, comodines de captura, servicio de correo y controladores.
Se ejecutan desde la carpeta de `BTP.sln` con:

```powershell
dotnet test
```

El plan completo, con las pruebas manuales ejecutadas y pendientes, está en [PRUEBAS.md](PRUEBAS.md).

## Llevarlo a producción

LocalDB es solo para desarrollo. Las opciones de servidor, la configuración, los respaldos y la lista de verificación antes de entregarlo al Centro están en [DESPLIEGUE.md](DESPLIEGUE.md).

## Subir a GitHub (repositorio público)

```powershell
cd ..            # carpeta donde está BTP.sln
git init
git add .
git commit -m "BTP: bolsa de trabajo con login de Google y servicio de correo"
git branch -M main
git remote add origin https://github.com/USUARIO/BTP-Bolsa-Trabajo-Poligono.git
git push -u origin main
```

Antes de subir, revisa que `appsettings.json` **no** tenga claves reales (deben quedar vacías). El `.gitignore` ya excluye `bin`, `obj`, los CV y los correos de prueba.

## Estructura

```
Scripts/                    respaldo-base-datos.sql (respaldo y restauración de SQL Server)

BTP.Tests/                  Pruebas automatizadas (xUnit + EF Core InMemory)
├── Apoyo/                  Base de datos de prueba, correo falso y configuración de controladores
├── Unitarias/              Modelos, validaciones, helpers y servicio de correo
└── Controladores/          Vacantes, postulaciones y panel de administración

BTP.Web/
├── Areas/Admin/            Panel del Centro (Resumen, Empresas, Vacantes, Categorías, Usuarios, Reporte mensual)
├── ArchivosPrivados/       CVs, llaves de cifrado y copias de correos de prueba (no se suben a GitHub)
├── Controllers/            Home, Cuenta (correo y Google), Vacantes, Postulaciones, Empresas, Candidatos
├── Data/                   ApplicationDbContext (relaciones) y SeedData (datos iniciales)
├── Helpers/                Roles, textos de enums y errores de Identity en español
├── Migrations/             Migraciones de Entity Framework
├── Models/                 Entidades con Data Annotations y ViewModels
├── Services/               Servicio de correo (SMTP), plantillas de los correos y reporte mensual
├── Views/                  Vistas Razor con Bootstrap 6 alfa
└── wwwroot/
    ├── css/site.css        Colores y estilos propios (variables --bs-primary-*)
    ├── img/                logo-btp.svg y portada-comunidad.svg (puedes cambiarlas por fotos)
    └── lib/                Bootstrap 6.0.0-alpha.1 y Bootstrap Icons (locales, sin CDN)
```

## Base de datos (5 tablas propias + Identity)

`AspNetUsers` (ApplicationUser) → `Empresas` (1 a 1) → `Vacantes` (1 a N) → `Postulaciones` (N a 1) ← `Candidatos` (1 a 1) ← `AspNetUsers`
`Categorias` (1 a N) → `Vacantes`
`AspNetUserLogins` guarda las cuentas de Google vinculadas.

## Reglas del negocio

- Una empresa solo puede publicar cuando el Centro la aprueba.
- Toda vacante nueva o editada pasa por revisión antes de mostrarse.
- Una vacante cerrada o con fecha de cierre vencida deja de aparecer al público.
- Un candidato no puede postularse dos veces a la misma vacante (índice único).
- El CV solo lo ven el propio candidato, las empresas a las que se postuló y el administrador.
- Si alguien entra con Google y ya tenía cuenta con ese correo, se vinculan automáticamente.
- El enlace para restablecer la contraseña vence en 3 horas y solo se puede usar una vez.

## Notas sobre Bootstrap 6 alfa

- Columnas responsivas: `md:col-6` en lugar de `col-md-6`.
- Botones: `btn-solid theme-primary`, `btn-outline theme-secondary`, `btn-subtle theme-danger`.
- Insignias y alertas: `badge theme-success`, `badge badge-subtle theme-warning`, `alert theme-info`.
- Colores de texto: `fg-2`, `fg-3`, `fg-danger` en lugar de `text-muted` y `text-danger`.
- Menú desplegable: `data-bs-toggle="menu"` + `.menu` / `.menu-item`.
- Menú móvil: `navbar lg:navbar-expand` con un `<dialog class="drawer">`.
- El JavaScript es un módulo: `<script type="module" src="bootstrap.bundle.min.js">`.
