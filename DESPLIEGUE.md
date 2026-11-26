# Guía de despliegue · BTP en producción

Esta guía explica qué hace falta para que el **Centro de Desarrollo Comunitario Polígono Guadalupe** use BTP de verdad, con sus datos guardados de forma segura.

> En desarrollo (tu computadora) BTP usa **SQL Server LocalDB**. LocalDB sirve para programar y probar, pero **no para producción**: vive en una sola laptop y nadie más puede entrar.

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
| Render / Railway | No ofrecen SQL Server administrado | Gratis o barato para APIs (como el backend de COP) | Sin un disco persistente de pago, los archivos se borran al reiniciar y se perderían los CV. **No recomendados para BTP** |

## 3. Configuración en el servidor

Estas variables se definen en el panel del servidor (Azure: *Configuración → Variables de entorno*; IIS: archivo `web.config` o variables del sistema). En variables de entorno, el `:` se escribe como `__` (doble guion bajo).

| Variable | Ejemplo / descripción |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__DefaultConnection` | Cadena de conexión del SQL Server del servidor |
| `Administrador__Correo` | Correo del administrador del Centro |
| `Administrador__Password` | Contraseña segura (mínimo 8, con mayúscula, minúscula, número y carácter especial) |
| `Archivos__CarpetaPrivada` | Carpeta permanente para CVs y llaves (p. ej. `D:\BTP\Privado` o `/home/btp-privado`) |
| `Autenticacion__Google__ClientId` / `ClientSecret` | Credenciales de Google |
| `Correo__Habilitado`, `Correo__Servidor`, `Correo__Puerto`, `Correo__Usuario`, `Correo__Password`, `Correo__Remitente` | Servicio de correo real (Gmail o un proveedor de envío) |

Después de publicar:

1. En **Google Cloud → Clientes → BTP web**, agrega la URI `https://TU-DOMINIO/signin-google`.
2. En **Google Auth Platform → Información de la marca**, agrega el dominio, la página de inicio y una página de **política de privacidad**; luego en **Público → Publicar app** para que cualquier persona del Polígono pueda entrar con Google.
3. Cambia Mailtrap *Sandbox* por envío real de correos.
4. Entra con el administrador y crea las categorías de los talleres que imparte el Centro.

## 4. Respaldos

| Qué respaldar | Cómo | Frecuencia sugerida |
|---|---|---|
| Base de datos | Script `Scripts/respaldo-base-datos.sql` (SQL Server/Express) · automático en Azure SQL | Diario |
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
- [ ] Base de datos en SQL Server del servidor (no LocalDB)
- [ ] Contraseña del administrador cambiada
- [ ] Carpeta privada en un disco permanente
- [ ] Google con el dominio real y publicado en producción
- [ ] Correo real configurado
- [ ] Primer respaldo hecho y probado (restaurado en otro equipo)
- [ ] Aviso de privacidad publicado
- [ ] Capacitación al personal del Centro
