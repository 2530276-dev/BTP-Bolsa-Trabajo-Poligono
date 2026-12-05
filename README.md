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
| Servidor | **Render** (Docker, plan gratis) — ver [DESPLIEGUE.md](DESPLIEGUE.md) |
| Base de datos | PostgreSQL en **Neon** (gratis; una rama para desarrollo y otra para el servidor) |
| Acceso a datos | Entity Framework Core 10 con migraciones |
| Autenticación | ASP.NET Core Identity con roles + **inicio de sesión con Google** (OAuth 2.0) |
| Correo | API de **Brevo** por HTTPS (correos reales, funciona en Render gratis) o SMTP con Gmail (`System.Net.Mail`) |
| Interfaz | Razor, Bootstrap 6 alfa, Bootstrap Icons |
| PDF del reporte | jsPDF y jsPDF-AutoTable (licencia MIT), se arma en el navegador |
| Servidor | Kestrel (incluido en ASP.NET Core) |

## Cómo cumple los requisitos de la actividad

| Requisito | Dónde está |
|---|---|
| Aplicación monolítica | Un solo proyecto (`BTP.Web`) con vistas, lógica y acceso a datos |
| Autenticación de terceros (Google) | Botón *Continuar con Google* en *Iniciar sesión* y *Crear cuenta* (`CuentaController.LoginExterno` / `CallbackExterno`) |
| Servicio de correo | `Services/ServicioCorreoBrevo.cs` (Brevo) y `Services/ServicioCorreoSmtp.cs` (Gmail): bienvenida, recuperación de contraseña, nueva postulación, cambio de estatus, empresa aprobada/rechazada, vacante publicada/rechazada |
| Personalización acorde al contexto | Colores, textos, categorías y datos de ejemplo basados en los talleres del Centro |
| Diseño limpio y flujo lógico | Registro → perfil → postulación → seguimiento; empresa → validación → vacante → revisión → publicación |
| Comodines de captura | Máscaras visibles: `6` = número, `X` = letra o número. Teléfono `666-666-6666`, RFC `XXXX666666XXX`, fechas `DD/MM/AAAA`; nombres solo letras y direcciones alfanuméricas. Se filtran al escribir y se validan en el servidor (`Helpers/Comodines.cs`) |

## Módulos

| Módulo | Quién lo usa | Qué hace | Requerimientos |
|---|---|---|---|
| Cuentas | Todos | Registro con correo o Google, inicio de sesión, recuperación de contraseña por correo. Bloqueo tras 3 intentos fallidos y cierre de sesión tras 15 minutos sin actividad | RN-01, RN-03, RN-04, RNN-01, RNN-07 |
| Perfil del participante | Participante | Datos personales, talleres cursados, disponibilidad de horario, habilidades, CV y opciones de privacidad | RN-05, RN-13, RN-15 |
| Constancias y portafolio | Participante | Sube constancias de talleres (PDF, JPG o PNG, 2 MB) y hasta 8 fotos de trabajos (JPG o PNG, 3 MB), validadas por su contenido real | RN-06, RN-07, RNN-03, RI-04 |
| Vacantes y búsqueda | Público / Negocio | Buscar por taller, tipo de puesto (empleo, aprendiz, por encargo), horario, modalidad y jornada. El negocio crea, edita, pausa, reanuda y elimina sus ofertas | RN-08, RN-09, RN-10, RNN-06 |
| Postulaciones | Participante / Negocio | El participante se postula y ve su estatus; el negocio revisa perfil y CV y cambia el estatus con aviso por correo | RN-11, RN-12, RN-16 |
| Negocios | Negocio / Público | Registro del negocio con persona de contacto. Directorio público de negocios aprobados | RN-02 |
| Buscar participantes | Negocio aprobado | Busca por taller cursado, habilidad y disponibilidad; ve el perfil completo y contacta al participante por correo sin ver su correo si no lo autorizó | RN-13, RN-14, RN-15, RI-06 |
| Panel de administración | Centro | Valida negocios y ofertas, verifica constancias, suspende cuentas y retira perfiles, reporte mensual, reporte por empresa (postulaciones y personas aceptadas) y exportaciones en Excel y PDF | RN-18, RN-19, RN-20, RNN-05, RNN-08, RI-05 |
| Borradores | Todos | Los formularios largos guardan lo escrito en el navegador; si se corta la conexión al enviar, se recupera | RNN-09 |
| Entrevistas | Negocio / Participante | El negocio agenda, reprograma o cancela entrevistas (presencial, en línea o telefónica) en postulaciones «En revisión» o «Entrevista»; el participante pide otro horario en BTP y confirma su asistencia desde la app COP. Avisos por correo y en la campanita | Nuevo (dic 2026) |
| Integración con COP | Participante con permiso | Si el participante lo autoriza en su perfil, sus entrevistas se muestran en la app COP del Centro, en su cuenta con el mismo correo; la asistencia se confirma solo desde COP: la app la pide y BTP la revisa y la aplica | Nuevo (dic 2026) |
| Modo oscuro | Todos | Botón de luna/sol en el encabezado; se recuerda en el navegador y, si nunca se eligió, sigue el tema del sistema (`js/tema.js`, variables al final de `site.css`) | Nuevo (dic 2026) |
| Ver contraseña | Todos | Botón de ojo en cada campo de contraseña para mostrar u ocultar lo escrito (`js/ver-contrasena.js`) | Nuevo (dic 2026) |
| Notificaciones | Todos con sesión | Campanita en el encabezado con el número de avisos sin leer: postulaciones, cambios de estatus, validaciones del Centro, mensajes de negocios y pendientes del administrador. Se revisa sola cada 30 segundos | RN-16 |

## Cómo ejecutarlo

Requisitos: **.NET 10 SDK** y una base de datos **PostgreSQL**. La más sencilla es una rama `desarrollo` en Neon (gratis); los pasos para crearla están en [DESPLIEGUE.md](DESPLIEGUE.md#render--neon).

Desde la carpeta donde está `BTP.sln`:

```powershell
# 1. Cadena de conexión de tu rama de desarrollo en Neon (se guarda fuera del código)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "postgresql://USUARIO:CLAVE@SERVIDOR/neondb?sslmode=require" --project BTP.Web

# 2. Herramienta de migraciones (solo la primera vez)
dotnet tool install --global dotnet-ef --version 10.*

# 3. Si la carpeta BTP.Web/Migrations no existe, créala (solo una vez)
dotnet ef migrations add InicialPostgres --project BTP.Web

# 4. Ejecutar (con recarga automática al guardar cambios)
dotnet watch --project BTP.Web
```

Abre **http://localhost:5231**. Al iniciar, la app aplica las migraciones y crea los roles, el administrador, las categorías y los datos de demostración.

Versión en internet: **https://btp-bolsa-trabajo-poligono.onrender.com** (el nombre exacto lo da Render al crear el servicio). En el plan gratis se duerme tras 15 minutos sin visitas: la primera visita tarda alrededor de un minuto en despertar.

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

### 2. Servicio de correo con Brevo (correos reales)

Brevo manda los correos de verdad a la bandeja de cada persona. El plan gratis permite **300 correos al día**.
La app usa su API por HTTPS, por eso también funciona en Render gratis (que bloquea los puertos de SMTP).

1. Crea una cuenta gratis en **brevo.com**.
2. Verifica el correo que aparecerá como remitente: menú de tu cuenta → **Senders, domains & dedicated IPs** → **Senders** → **Add a sender**. Brevo manda un código a ese correo.
3. Crea la clave: menú de tu cuenta → **SMTP & API** → pestaña **API Keys** → **Generate a new API key**. Empieza con `xkeysib-` y solo se ve una vez.
4. Guárdalas (dentro de `BTP.Web`):
   ```powershell
   dotnet user-secrets set "Correo:Habilitado" "true"
   dotnet user-secrets set "Correo:ApiKey" "xkeysib-TU_CLAVE"
   dotnet user-secrets set "Correo:Remitente" "el-correo-que-verificaste@gmail.com"
   ```
5. Reinicia con `dotnet watch`, regístrate con un correo tuyo o usa *¿Olvidaste tu contraseña?* y revisa tu bandeja (y la carpeta de spam).

Si Brevo rechaza un correo, el motivo queda en la terminal (o en *Logs* de Render). Los dos más comunes:
- **Remitente sin verificar**: repite el paso 2 con el mismo correo que pusiste en `Correo:Remitente`.
- **IP no autorizada**: en Brevo → **Security** → **Authorized IPs** → **Deactivate blocking** para la API (Render cambia de IP).

**Opción: Gmail por SMTP** (solo en tu computadora; en Render gratis los puertos 465 y 587 están bloqueados). Activa la verificación en 2 pasos, crea una *contraseña de aplicación* en *Seguridad → Contraseñas de aplicaciones* y usa:
```powershell
dotnet user-secrets set "Correo:Habilitado" "true"
dotnet user-secrets set "Correo:Proveedor" "Smtp"
dotnet user-secrets set "Correo:Servidor" "smtp.gmail.com"
dotnet user-secrets set "Correo:Puerto" "587"
dotnet user-secrets set "Correo:Usuario" "tucuenta@gmail.com"
dotnet user-secrets set "Correo:Password" "abcd efgh ijkl mnop"
dotnet user-secrets set "Correo:Remitente" "tucuenta@gmail.com"
```

### 3. Integración con COP (entrevistas en la app del Centro)

**Qué hace.** Las entrevistas de trabajo se agendan, cambian y cancelan **solo en BTP**: son un asunto entre la empresa y el candidato. La asistencia se confirma **solo desde la app COP** (BTP la revisa y la registra); en BTP el candidato puede pedir otro horario. Si el candidato activa en *Mi perfil* la casilla «Mostrar mis entrevistas en la app COP del Centro» (apagada por defecto), BTP manda sus entrevistas al backend de COP para que él las vea en la app, en su cuenta de COP que tenga **el mismo correo** que su cuenta de BTP. Desde COP **pide** «Confirmar asistencia» (ver *El regreso*, abajo); en BTP no hay botón para confirmar. El Centro no las administra ni las ve.

| Momento | Envío a COP |
|---|---|
| La empresa agenda o reprograma, el candidato pide otro horario (en BTP) o confirma (desde COP), la empresa la marca como realizada | `PUT {UrlBase}/integracion/btp/entrevistas/{id}` con el JSON de abajo |
| La empresa cancela, el candidato quita el permiso, se borra la vacante (y con ella la postulación) | `DELETE {UrlBase}/integracion/btp/entrevistas/{id}` |
| El candidato activa el permiso | `PUT` de sus entrevistas activas |

Cada petición lleva el encabezado `X-Clave-Integracion: {Cop:ClaveIntegracion}`. Cuerpo del `PUT` (camelCase):

```json
{
  "correoCandidato": "rosa@correo.mx",
  "empresa": "Barbería Don Chuy",
  "puesto": "Barbero o barbera",
  "fecha": "2026-12-15",
  "hora": "10:30",
  "duracionMinutos": 30,
  "modalidad": "Presencial",
  "lugar": "Calle Hidalgo 120, Tulancingo",
  "enlace": null,
  "notas": "Pregunta por Luis.",
  "estado": "Programada",
  "urlBtp": "https://btp-bolsa-trabajo-poligono.onrender.com/Postulaciones/Entrevista/7"
}
```

`lugar` es la dirección completa escrita por la empresa (calle, número, colonia y Tulancingo). Solo la app COP muestra el botón «Cómo llegar», que abre `https://www.google.com/maps/search/?api=1&query={lugar}` (BTP muestra la dirección como texto, sin mapa). `modalidad`: `Presencial` · `En línea` · `Telefónica`. `estado`: `Programada` · `Confirmada` · `Cambio solicitado` · `Cancelada` · `Realizada`. La fecha y la hora son de Tulancingo (America/Mexico_City), sin convertir a UTC.

**El regreso: confirmar asistencia desde COP.** Es la única acción que llega de COP a BTP. COP no cambia nada por su cuenta: solo **pide** la confirmación; BTP revisa la clave, que el correo sea del candidato de esa entrevista (y que haya dado permiso) y que todavía se pueda confirmar. Si todo está bien la confirma (correo y aviso a la empresa) y después manda a COP el `PUT` con `"estado": "Confirmada"`. Reprogramar y cancelar siguen siendo solo de la empresa en BTP.

```http
POST {UrlPublicaBtp}/integracion/cop/entrevistas/{idEntrevista}/confirmar
X-Clave-Retorno: {Cop:ClaveRetorno}
Content-Type: application/json

{ "correoCandidato": "rosa@correo.mx" }
```

`correoCandidato` es el correo del usuario con la sesión abierta en COP (COP lo toma de su sesión; el usuario no lo escribe). Respuestas, siempre con `{ "estado", "mensaje" }`:

| Código | Cuándo | Qué hace COP |
|---|---|---|
| 200 | Confirmada (o ya lo estaba) | Muestra `mensaje` y pone el estado en «Confirmada» |
| 401 | Falta la clave o no es la de retorno | Revisar la configuración de COP |
| 404 | La entrevista no existe, no es de ese correo o el candidato quitó el permiso | Quitarla de la lista |
| 409 | Ya no se puede confirmar (cancelada, realizada o ya pasó la hora); `estado` trae el actual | Mostrar `mensaje` y el estado |
| 503 | BTP no tiene configurada la clave de retorno | Avisar que no está disponible |

La clave de retorno es **distinta** de la de envío: con la de envío no se puede confirmar, y con la de retorno no se pueden mandar entrevistas a COP.

**Nunca hace esperar a nadie.** COP en Render gratis tarda hasta un minuto en despertar. Por eso la empresa y el candidato solo guardan el envío en la tabla `EnviosCopPendientes`; el servicio en segundo plano `ServicioEnviosCop` lo manda en unos segundos y, si COP falla, lo reintenta con espera creciente (1, 2, 4, 8… minutos, hasta 60) durante 24 horas. En *Admin → Resumen → Integración con COP* se ven los envíos pendientes, el último error y el botón *Reintentar ahora* (solo conteos y errores, nunca datos de las entrevistas).

**Enlaces entre las dos apps.** BTP tiene la página pública **`/app-cop`** («App COP del Centro») con *Descargar APK* (Android 7 o superior) y *Abrir COP Web*. Se llega desde *Inicio* («Conoce la app COP»), el pie de página, *Mi perfil* y el aviso de cada entrevista en *Mis postulaciones*. Los enlaces salen de `Cop:UrlWebCop` y `Cop:UrlApkCop`; el APK se descarga de `https://github.com/2530782/cop/releases/latest/download/COP.apk`, así que el equipo de COP debe publicar cada versión como *Release* en GitHub con el archivo llamado exactamente `COP.apk` (si `UrlApkCop` queda vacío, el botón no se muestra). COP, a su vez, tiene un botón «Bolsa de Trabajo (BTP)» que abre BTP.

**Configuración.** La sección `Cop` de `appsettings.json` trae `UrlBase` (`https://cop-backend-30vg.onrender.com`), `UrlPublicaBtp`, `UrlWebCop` y `UrlApkCop`. La clave **nunca** va en el código ni en GitHub; debe ser la misma que tiene configurada COP:

```powershell
# En tu computadora (dentro de BTP.Web)
dotnet user-secrets set "Cop:ClaveIntegracion" "LA_CLAVE_QUE_DA_EL_EQUIPO_DE_COP"
dotnet user-secrets set "Cop:ClaveRetorno" "OTRA_CLAVE_PARA_EL_REGRESO"
```

En Render: *Environment* → agregar `Cop__ClaveIntegracion` y `Cop__ClaveRetorno` con las mismas claves (y revisar que `Cop__UrlPublicaBtp` sea la dirección de BTP). Sin clave, BTP funciona igual y los envíos esperan en la cola.

**Cómo se prueba.**
- Automáticas: `EntrevistasReglasTests`, `EntrevistasControllerTests`, `IntegracionCopTests` (COP simulado con un `HttpMessageHandler` falso que revisa el método, la ruta, la clave y el JSON) y `RetornoCopTests` (la confirmación que pide COP).
- Manuales: casos PM-44 a PM-55 de [PRUEBAS.md](PRUEBAS.md). Para la prueba de punta a punta: candidato con permiso y cuenta en COP con el mismo correo → la empresa agenda en BTP → en *Integración con COP* el pendiente baja a 0 → la entrevista aparece en COP → al cancelar desaparece.

Archivos: `Controllers/EntrevistasController.cs`, `Controllers/IntegracionCopApiController.cs` (regreso), `Services/ReglasEntrevista.cs`, `Services/RespuestasEntrevista.cs`, `Services/Cop/` (`OpcionesCop`, `ClienteCop`, `ColaCop`, `ProcesadorEnviosCop`, `ServicioEnviosCop`), `Helpers/HoraMexico.cs`, `Views/Entrevistas/` y `Areas/Admin/Controllers/IntegracionCopController.cs`.

## Usuarios de prueba

| Rol | Correo | Contraseña |
|---|---|---|
| Administrador | admin@btp.mx | Admin1234! |
| Empresa (aprobada) · Barbería Don Chuy | empresa@demo.mx | Demo1234! |
| Empresa (aprobada) · Karla Nails Studio | unas@demo.mx | Demo1234! |
| Empresa (pendiente) · Velas Luz de Tulancingo | velas@demo.mx | Demo1234! |
| Participante (perfil visible, uñas y LSM) | candidato@demo.mx | Demo1234! |
| Participante (perfil visible, barbería) | jose@demo.mx | Demo1234! |
| Participante (perfil privado, velas y LSM) | daniela@demo.mx | Demo1234! |
| Participantes del historial del reporte por empresa (4 aceptados entre Barbería Don Chuy y Karla Nails; otros en proceso, no seleccionados o retirados) | ana@, pedro@, carmen@, jorge@, lucia@ y raul@demo.mx | Demo1234! |

Los correos `@demo.mx` no existen: Brevo no puede entregarles sus avisos. Para ver un correo real, regístrate con un correo tuyo.

## Flujo para la demostración

1. **Crear cuenta → Continuar con Google** → elegir *Busco empleo* → el correo de bienvenida llega a tu bandeja.
2. Completar el perfil, subir un CV en PDF y postularse a *Barbero o barbera*.
3. Entrar como **empresa@demo.mx** → *Mis vacantes* → *Postulantes* → *Revisar* → cambiar a **Entrevista** con un comentario → si el candidato se registró con un correo real, le llega el aviso.
4. Entrar como **admin@btp.mx** → *Empresas* → aprobar *Velas Luz de Tulancingo*, y en *Vacantes* publicar la que está en revisión.
5. Cerrar sesión → *¿Olvidaste tu contraseña?* → abrir el enlace del correo y crear una nueva.

## Pruebas

El proyecto `BTP.Tests` tiene **233 pruebas automatizadas** (xUnit) de modelos, validaciones, comodines de captura, archivos, seguridad, correo, exportaciones y controladores.
Se ejecutan desde la carpeta de `BTP.sln` con:

```powershell
dotnet test
```

El plan completo, con las pruebas manuales ejecutadas y pendientes, está en [PRUEBAS.md](PRUEBAS.md).

## Llevarlo a producción

Los pasos para publicarla en **Render + Neon**, la configuración, los respaldos y la lista de verificación antes de entregarla al Centro están en [DESPLIEGUE.md](DESPLIEGUE.md).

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
Dockerfile                  Imagen para publicar en Render
render.yaml                 Configuración del servicio en Render (Blueprint)
Scripts/                    respaldo-base-datos.sql (respaldo de la versión anterior en SQL Server)

BTP.Tests/                  Pruebas automatizadas (xUnit + EF Core InMemory)
├── Apoyo/                  Base de datos de prueba, correo falso y configuración de controladores
├── Unitarias/              Modelos, validaciones, helpers y servicio de correo
└── Controladores/          Vacantes, postulaciones y panel de administración

BTP.Web/
├── Areas/Admin/            Panel del Centro (Resumen, Empresas, Vacantes, Constancias, Usuarios, Reportes y exportaciones)
├── ArchivosPrivados/       En la computadora: CVs, constancias, portafolio, llaves y copias de correos (no se suben a GitHub).
│                           En Render se guardan dentro de la base de datos (tabla ArchivosGuardados)
├── Controllers/            Home, Cuenta (correo y Google), Vacantes, Postulaciones, Empresas, Candidatos, Participantes
├── Data/                   ApplicationDbContext (relaciones), SeedData (datos iniciales) y Demo/ (constancias y fotos de ejemplo)
├── Helpers/                Roles, enums, comodines, Seguridad (intentos e inactividad), Privacidad y ValidadorArchivos
├── Migrations/             Migraciones de Entity Framework
├── Models/                 Entidades con Data Annotations y ViewModels
├── Services/               Correo (SMTP) y sus plantillas, reporte mensual y por empresa, exportaciones, notificaciones y almacén de archivos
├── Views/                  Vistas Razor con Bootstrap 6 alfa
└── wwwroot/
    ├── css/site.css        Colores y estilos propios (variables --bs-primary-*)
    ├── img/                logo-btp.svg y portada-comunidad.svg (puedes cambiarlas por fotos)
    └── lib/                Bootstrap 6.0.0-alpha.1, Bootstrap Icons y jsPDF (locales, sin CDN)
```

## Base de datos (8 tablas propias + Identity)

`AspNetUsers` (ApplicationUser) → `Empresas` (1 a 1) → `Vacantes` (1 a N) → `Postulaciones` (N a 1) ← `Candidatos` (1 a 1) ← `AspNetUsers`
`Categorias` (catálogo de talleres, 1 a N) → `Vacantes`, `TalleresCursados` y `Constancias`
`Candidatos` (1 a N) → `TalleresCursados`, `Constancias` y `FotosPortafolio`
`AspNetUserLogins` guarda las cuentas de Google vinculadas.
`Postulaciones` (1 a N) → `Entrevistas`; `EnviosCopPendientes` es la cola de envíos a COP (solo el id de la entrevista y la operación, sin datos personales).

## Reglas del negocio

| Regla | Requerimiento |
|---|---|
| Un negocio solo puede publicar cuando el Centro lo aprueba, y debe registrar una persona de contacto | RN-02, RNN-05 |
| Toda oferta nueva o editada pasa por revisión antes de mostrarse | RNN-05 |
| Una oferta pausada o con fecha de cierre vencida deja de aparecer al público, pero conserva sus postulaciones. Solo se pausa una oferta publicada y al reanudarla se vuelve a publicar | RN-09 |
| Un participante no puede postularse dos veces a la misma oferta (índice único) | RN-11 |
| Los talleres son fijos (se cargan al iniciar la app); ya no se administran desde el panel | — |
| Toda constancia nueva queda «Pendiente de verificación»; el Centro la verifica o la rechaza con motivo obligatorio y avisa por correo | RN-06, RN-18 |
| Los archivos se validan por su contenido real y tamaño, se guardan fuera de `wwwroot` y se sirven revisando permisos | RNN-03, RI-04 |
| En el buscador de negocios solo aparecen participantes que activaron «Mostrar mi perfil a los negocios» (apagado por defecto) y que no fueron retirados ni suspendidos | RN-13, RN-20 |
| El negocio solo ve el teléfono y el correo que el participante autorizó; el botón Contactar manda el mensaje por correo sin revelar el correo del participante | RN-15, RI-06 |
| Un negocio ve las constancias de un participante solo cuando están verificadas | RN-14 |
| El CV solo lo ven el propio participante, los negocios a los que se postuló y el Centro | RN-14 |
| Al suspender una cuenta el Centro escribe un motivo general; la persona lo ve al intentar entrar y su sesión abierta se cierra en menos de un minuto | RN-19, RNN-08 |
| 3 intentos fallidos seguidos bloquean la cuenta 10 minutos; el mensaje dice el tiempo restante | RNN-01 |
| La sesión se cierra tras 15 minutos sin actividad (con aviso al minuto 14), aunque se marque «Mantener sesión iniciada» | RNN-07 |
| Si alguien entra con Google y ya tenía cuenta con ese correo, se vinculan automáticamente | RN-03 |
| El enlace para restablecer la contraseña vence en 3 horas y solo se puede usar una vez | RN-04 |

## Notas sobre Bootstrap 6 alfa

- Columnas responsivas: `md:col-6` en lugar de `col-md-6`.
- Botones: `btn-solid theme-primary`, `btn-outline theme-secondary`, `btn-subtle theme-danger`.
- Insignias y alertas: `badge theme-success`, `badge badge-subtle theme-warning`, `alert theme-info`.
- Colores de texto: `fg-2`, `fg-3`, `fg-danger` en lugar de `text-muted` y `text-danger`.
- Menú desplegable: `data-bs-toggle="menu"` + `.menu` / `.menu-item`.
- Menú móvil: `navbar lg:navbar-expand` con un `<dialog class="drawer">`.
- El JavaScript es un módulo: `<script type="module" src="bootstrap.bundle.min.js">`.
