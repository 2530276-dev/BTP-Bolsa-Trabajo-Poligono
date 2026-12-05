# Guía de despliegue · BTP en producción

Esta guía explica qué hace falta para que el **Centro de Desarrollo Comunitario Polígono Guadalupe** use BTP de verdad, con sus datos guardados de forma segura.

> **Servidor elegido: Render (plan gratis) + base de datos PostgreSQL en Neon (gratis, no expira).**
> Los pasos están en la sección [Render + Neon](#render--neon). Las demás opciones quedan como referencia.

## Render + Neon

**Por qué así:** Render publica la app desde GitHub con Docker y le da una dirección `https://…onrender.com`. Render no tiene SQL Server y su base gratis se borra a los 30 días, por eso la base vive en **Neon** (PostgreSQL gratis que no expira). El disco de Render se borra cada vez que se reinicia, así que los **CV, constancias, fotos y llaves de las sesiones se guardan dentro de la base** (`Archivos__Almacen = BaseDatos`).

### A. Base de datos en Neon

1. Entra a **https://neon.com** → *Sign up* (puedes entrar con tu cuenta de GitHub).
2. *Create project*: nombre `btp`, versión de PostgreSQL la que proponga, región **AWS US East 2 (Ohio)** (la misma región que Render).
3. Neon crea la rama **production**. Crea otra para programar en tu computadora: *Branches → New branch* → nombre `desarrollo`.
4. En cada rama: botón **Connect** → copia la cadena que empieza con `postgresql://…` (desactiva *Connection pooling* para copiar la conexión directa). Guarda las dos:
   - `desarrollo` → para tu computadora.
   - `production` → para Render.

### B. Preparar el proyecto en tu computadora (una sola vez)

Desde la carpeta donde está `BTP.sln`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "CADENA_DE_LA_RAMA_desarrollo" --project BTP.Web
dotnet tool install --global dotnet-ef --version 10.*
dotnet ef migrations add InicialPostgres --project BTP.Web
dotnet watch --project BTP.Web
```

La app crea las tablas en Neon y carga los datos de ejemplo. Revisa que funcione y luego sube los cambios a GitHub (incluida la carpeta nueva `BTP.Web/Migrations`):

```powershell
git add .
git commit -m "PostgreSQL (Neon) y despliegue en Render"
git push
```

### C. Publicar en Render

1. Entra a **https://render.com** → *Get Started* → entra con tu cuenta de **GitHub**.
2. *New → Blueprint* → elige el repositorio **BTP-Bolsa-Trabajo-Poligono**. Render lee el archivo `render.yaml`.
3. Render pide los valores marcados como secretos:

| Variable | Qué poner |
|---|---|
| `ConnectionStrings__DefaultConnection` | La cadena de la rama **production** de Neon |
| `Administrador__Correo` | Correo del administrador (p. ej. `admin@btp.mx`) |
| `Administrador__Password` | Contraseña segura: 8+ caracteres, mayúscula, minúscula, número y carácter especial (no `Admin1234!`) |
| `Autenticacion__Google__ClientId` / `ClientSecret` | Las de Google (o vacías si no se usará Google) |
| `Correo__ApiKey` | La clave de la API de Brevo (`xkeysib-…`), o vacía si todavía no se mandarán correos |
| `Correo__Remitente` | El correo verificado como remitente en Brevo, o vacío |
| `Cop__ClaveIntegracion` | La clave de integración que da el equipo de COP (la misma que tiene COP), o vacía si todavía no se conecta |
| `Cop__ClaveRetorno` | La clave con la que COP pide confirmaciones a BTP (distinta de la anterior y la misma que tiene COP), o vacía para no aceptarlas |

4. *Apply*. La primera compilación tarda de 5 a 10 minutos. Cuando diga **Live**, abre la dirección `https://….onrender.com`.
5. Cada `git push` a `main` vuelve a publicar la app sola.

**Datos de ejemplo:** `render.yaml` trae `SembrarDatosDemo` y `PermitirDemoEnServidor` en `true` para la presentación (cuentas `empresa@demo.mx`, `candidato@demo.mx`… con `Demo1234!`). Cuando el Centro la use con datos reales, cámbialos a `false` en *Environment* y usa una base nueva.

**COP:** si el servicio ya existía antes de la integración, Render no pide la variable nueva: agrégalas en *Environment* → *Add Environment Variable* → `Cop__ClaveIntegracion` y `Cop__ClaveRetorno`. `Cop__UrlBase` y `Cop__UrlPublicaBtp` llegan solas desde `render.yaml`. Detalles en el README, sección *Integración con COP*.

**Google:** en Google Cloud agrega `https://TU-SERVICIO.onrender.com/signin-google` como URI de redireccionamiento autorizada.

**Correo:** Render gratis bloquea los puertos de SMTP (25, 465 y 587), por eso la app manda los correos con la **API de Brevo** por HTTPS. Cómo sacar la clave y verificar el remitente: README, sección *Servicio de correo con Brevo*. En Brevo → **Security** → **Authorized IPs**, desactiva el bloqueo de IP para la API, porque la IP de Render cambia. Si `Correo__ApiKey` o `Correo__Remitente` quedan vacíos, la app funciona igual, pero no manda correos.

### Límites del plan gratis

| Límite | Qué significa |
|---|---|
| Se duerme tras 15 minutos sin visitas | La primera visita después tarda ~1 minuto en cargar. Ábrela unos minutos antes de presentar |
| 750 horas al mes | Alcanza para un servicio encendido todo el mes |
| Neon gratis: 1 GB por proyecto y 100 horas de cómputo al mes | Suficiente para cientos de usuarios con CV y fotos de hasta 2–3 MB. La base se duerme tras 5 minutos sin uso y despierta sola |
| Historial de solo 6 horas en Neon | Haz respaldos con `pg_dump` (sección 4) |

> En la versión anterior BTP usaba **SQL Server LocalDB**. Ahora usa PostgreSQL tanto en la computadora (rama `desarrollo` de Neon) como en el servidor (rama `production`).

## 1. Qué ya está preparado en el código

| Protección | Cómo funciona |
|---|---|
| Base de datos real | SQL Server con migraciones de Entity Framework; al arrancar aplica las migraciones pendientes sin borrar datos |
| Integridad de datos | Llaves foráneas, campos obligatorios e índices únicos (un usuario = un perfil; una postulación por vacante y candidato) |
| Sin datos de prueba | En el entorno **Production** nunca se cargan las empresas ni las vacantes de ejemplo |
| Administrador seguro | En **Production** la app **no arranca** si la contraseña del administrador es la de ejemplo (`Admin1234!`) o está vacía |
| Archivos privados | Los CV en PDF se guardan fuera de `wwwroot`; la carpeta se configura con `Archivos:CarpetaPrivada` |
| Sesiones estables | Las llaves de cifrado se guardan en disco (`ArchivosPrivados/llaves`): las sesiones y los enlaces de "olvidé mi contraseña" siguen sirviendo después de reiniciar |
| Proxy / HTTPS | Respeta el `https` original cuando el servidor está detrás de un proxy (Azure, Nginx) |
| Secretos fuera del código | Claves de Google, correo y base de datos por *user-secrets* o variables de entorno, nunca en GitHub |

## 2. Opciones de servidor

| Opción | Base de datos | Ventajas | A considerar |
|---|---|---|---|
| **Azure App Service + Azure SQL** | Azure SQL Database | Respaldos automáticos, HTTPS incluido, disco permanente; créditos para estudiantes con GitHub Education / Azure for Students | Al terminar los créditos tiene costo; alguien del Centro debe ser dueño de la cuenta |
| **Computadora del Centro con IIS** | SQL Server Express (gratis) | Sin costo mensual; los datos se quedan en el Centro | La PC debe estar siempre encendida; hay que abrir acceso desde internet y hacer respaldos manuales |
| **Hosting ASP.NET con SQL Server** (p. ej. MonsterASP.NET, Somee) | SQL Server del proveedor | Fácil de publicar desde Visual Studio | Planes gratuitos con límites de espacio y tráfico; revisar si respaldan los datos |
| **Render + Neon** (elegida) | PostgreSQL en Neon | Gratis, se publica sola con cada `git push`, HTTPS incluido | Se duerme sin visitas; los archivos van dentro de la base porque el disco se borra al reiniciar |

## 3. Configuración en el servidor

Estas variables se definen en el panel del servidor (Azure: *Configuración → Variables de entorno*; IIS: archivo `web.config` o variables del sistema). En variables de entorno, el `:` se escribe como `__` (doble guion bajo).

| Variable | Ejemplo / descripción |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | Cadena de conexión de PostgreSQL (acepta la dirección `postgresql://…` de Neon) |
| `Archivos__Almacen` | `BaseDatos` en Render (archivos dentro de la base) o `Disco` en un servidor con disco permanente |
| `Administrador__Correo` | Correo del administrador del Centro |
| `Administrador__Password` | Contraseña segura (mínimo 8, con mayúscula, minúscula, número y carácter especial) |
| `Archivos__CarpetaPrivada` | Carpeta permanente para CVs y llaves (p. ej. `D:\BTP\Privado` o `/home/btp-privado`) |
| `Autenticacion__Google__ClientId` / `ClientSecret` | Credenciales de Google |
| `Correo__Habilitado`, `Correo__Proveedor`, `Correo__ApiKey`, `Correo__Remitente` | Correo real con Brevo (`Proveedor = Brevo`) |
| `Correo__Servidor`, `Correo__Puerto`, `Correo__Usuario`, `Correo__Password` | Solo con `Proveedor = Smtp` (Gmail u otro servidor SMTP) |

Después de publicar:

1. En **Google Cloud → Clientes → BTP web**, agrega la URI `https://TU-DOMINIO/signin-google`.
2. En **Google Auth Platform → Información de la marca**, agrega el dominio, la página de inicio y una página de **política de privacidad**; luego en **Público → Publicar app** para que cualquier persona del Polígono pueda entrar con Google.
3. Configura Brevo (clave y remitente verificado) para que los correos lleguen.

## 4. Respaldos

| Qué respaldar | Cómo | Frecuencia sugerida |
|---|---|---|
| Base de datos (incluye CV, constancias y fotos en Render) | `pg_dump "CADENA_DE_NEON" -Fc -f btp-AAAA-MM-DD.dump` (se restaura con `pg_restore`) · Neon guarda además 6 horas de historial | Diario o semanal |
| Carpeta privada (CVs y llaves) | Copiar la carpeta `Archivos:CarpetaPrivada` a otro disco o a la nube | Semanal |
| Código | Repositorio en GitHub | En cada cambio |

Guarda al menos una copia **fuera** del equipo del servidor, por ejemplo en una memoria USB o en una nube del Centro.

## 5. Preguntas para el ing. Vicente Romero (Centro)

1. ¿El Centro tiene una computadora que pueda quedarse encendida, o prefiere un servicio en la nube?
2. ¿Hay presupuesto mensual para hosting? ¿Cuánto?
3. ¿El Centro tiene o quiere un dominio propio (por ejemplo `bolsapoligono.org`)?
4. ¿Qué correo institucional se usará para enviar los avisos?
5. ¿Quién será el administrador de BTP y quién hará los respaldos?
6. ¿Qué otros talleres imparte el Centro, para crear sus categorías?
7. ¿Se necesita aviso de privacidad propio del Centro? (BTP guarda nombres, teléfonos y CVs: datos personales protegidos por la ley mexicana).

## 6. Lista de verificación antes de entregar

- [ ] Servidor elegido y publicado
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Base de datos en la rama `production` de Neon (no la de desarrollo)
- [ ] Contraseña del administrador cambiada
- [ ] Carpeta privada en un disco permanente
- [ ] Google con el dominio real y publicado en producción
- [ ] Correo real configurado
- [ ] Primer respaldo hecho y probado (restaurado en otro equipo)
- [ ] Aviso de privacidad publicado
- [ ] Capacitación al personal del Centro
