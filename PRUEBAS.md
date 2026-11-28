# Plan y resultados de pruebas · BTP

Este documento junta las **pruebas automatizadas** (proyecto `BTP.Tests`) y las **pruebas manuales** de la aplicación, con su estado: **ejecutada** o **pendiente**.

## Cómo ejecutar las pruebas automatizadas

Desde la carpeta donde está `BTP.sln`:

```powershell
dotnet test
```

Para ver el nombre de cada prueba:

```powershell
dotnet test --logger "console;verbosity=detailed"
```

En Visual Studio: **Prueba → Explorador de pruebas → Ejecutar todas**.
En VS Code con C# Dev Kit: ícono del matraz (**Testing**) en la barra lateral → ▶.

## Suite de pruebas automatizadas (xUnit)

**Herramientas:** xUnit 2.9 · Entity Framework Core InMemory (una base de datos nueva por prueba) · ASP.NET Core Identity real · servicio de correo falso que guarda los mensajes "enviados".

| # | Elemento probado | Archivo | Pruebas | Qué se comprueba |
|---|---|---|---|---|
| 1 | Modelo **Vacante** | `Unitarias/VacanteTests.cs` | 9 | Salario mínimo ≤ máximo, fecha de cierre no pasada, cuándo una vacante está vigente |
| 2 | **Validaciones** (Data Annotations) | `Unitarias/ValidacionModelosTests.cs` | 16 | RFC, correo, campos obligatorios, icono de categoría, contraseña y confirmación, largo del mensaje |
| 3 | **EnumHelper** | `Unitarias/EnumHelperTests.cs` | 13 | Textos de estatus, colores de las etiquetas y formato del salario en pesos |
| 4 | **Plantillas de correo** | `Unitarias/CorreoTests.cs` | 5 | Datos y botón en cada correo; se escapa el HTML que escribe el usuario (evita inyección) |
| 5 | **Servicio de correo SMTP** | `Unitarias/CorreoTests.cs` | 3 | Modo prueba guarda copia; sin destinatario no envía; si el servidor falla la app no se cae |
| 6 | **Errores de Identity en español** | `Unitarias/CorreoTests.cs` | 2 | Mensajes de contraseña y correo duplicado traducidos |
| 7 | **VacantesController** | `Controladores/VacantesControllerTests.cs` | 9 | Cada empresa solo ve sus vacantes en *Mis vacantes*; solo se ven vacantes publicadas y vigentes, filtros, búsqueda, paginación, empresa pendiente no publica, una empresa no edita vacantes ajenas, cerrar vacante |
| 8 | **PostulacionesController** | `Controladores/PostulacionesControllerTests.cs` | 8 | Postularse y avisar a la empresa, no duplicar, pedir perfil, no postular a vacante cerrada, cambio de estatus con aviso al candidato, otra empresa no puede cambiarlo, reglas para retirar |
| 9 | **Panel de administración** | `Controladores/AdminControllersTests.cs` | 7 | Aprobar/rechazar empresas con correo, motivo obligatorio, publicar vacantes solo de empresas aprobadas, categorías con vacantes no se borran, nombres repetidos |
| 10 | **Comodines, máscaras y contraseña** | `Unitarias/ComodinesTests.cs` | 47 | Máscaras `666-666-6666`, `XXXX666666XXX` y `DD/MM/AAAA`; numérico, alfabético, alfanumérico y RFC; fechas inexistentes (31/02) rechazadas; contraseña con 8+ caracteres, minúscula, mayúscula, número y carácter especial; el inicio de sesión no bloquea cuentas existentes |
| 11 | **EmpresasController** | `Controladores/EmpresasControllerTests.cs` | 1 | El teléfono se guarda sin la máscara (solo dígitos) y el RFC en mayúsculas |
| 12 | **Reporte mensual** | `Unitarias/ReportesTests.cs` | 9 | Solo cuenta lo del mes elegido y lo compara con el anterior, postulaciones por día, contrataciones, usuarios por rol, bitácora ordenada y sin eventos repetidos, vacantes más solicitadas, CSV con acentos y mes inválido |
| | **Total** | | **129** (incluye casos de cada `[Theory]`) | |

**Resultado de la última ejecución:** 129 de 129 correctas (0 fallidas).

Además se comprobó que las pruebas **detectan errores**: al introducir a propósito dos fallos en el código (permitir postulaciones duplicadas y tratar como vencida una vacante que cierra hoy), fallaron exactamente las 2 pruebas correspondientes.

## Pruebas manuales

Última ejecución completa: **27/11/2026**, con los datos de ejemplo (`admin@btp.mx`, `empresa@demo.mx`, `candidato@demo.mx`) y una cuenta nueva de prueba (Rosa Martínez). Las capturas de evidencia de cada caso están en `Evidencias/`.

| ID | Caso de prueba | Pasos principales | Resultado esperado | Estado |
|---|---|---|---|---|
| PM-01 | Registro con correo y contraseña | Crear cuenta → *Busco empleo* → llenar datos | Entra a *Completa tu perfil* y llega correo de bienvenida | ✅ Ejecutada |
| PM-01b | Reglas de la contraseña | En *Crear cuenta* escribir `Rosa2026` y luego agregar `#` | La lista palomea cada regla; sin carácter especial no deja crear la cuenta | ✅ Ejecutada |
| PM-02 | Inicio de sesión con **Google** (usuario nuevo) | *Continuar con Google* → elegir cuenta → *Un paso más* | Cuenta creada con el nombre de Google | ✅ Ejecutada |
| PM-03 | Correo de bienvenida | Después de PM-02, revisar Mailtrap | Llega *Bienvenido a la Bolsa de Trabajo Polígono* | ✅ Ejecutada |
| PM-04 | Solicitar recuperación de contraseña | *¿Olvidaste tu contraseña?* → correo | Llega *Restablece tu contraseña de BTP* a Mailtrap | ✅ Ejecutada |
| PM-05 | Restablecer contraseña con el enlace | Abrir enlace del correo → nueva contraseña → iniciar sesión | Entra con la contraseña nueva; el enlace no se puede reutilizar | ✅ Ejecutada |
| PM-06 | Completar perfil de candidato | Llenar teléfono, colonia, escolaridad | *Tu perfil se guardó correctamente* | ✅ Ejecutada |
| PM-07 | Subir CV en PDF | Perfil → elegir PDF → guardar → *ver PDF* | Se abre el PDF; un archivo que no es PDF se rechaza | ✅ Ejecutada |
| PM-08 | Consultar vacantes disponibles | Menú *Vacantes* | Se ven solo las vacantes publicadas de los talleres | ✅ Ejecutada |
| PM-09 | Buscar y filtrar vacantes | Escribir *velas*, elegir categoría o modalidad | Solo aparecen las que coinciden | ✅ Ejecutada |
| PM-10 | Postularse a una vacante | Detalle de *Barbero o barbera* → mensaje → *Postularme* | Aparece en *Mis postulaciones* como *Enviada* | ✅ Ejecutada |
| PM-11 | Aviso a la empresa por correo | Después de PM-10, revisar Mailtrap | Llega *Nueva postulación: Barbero o barbera* | ✅ Ejecutada |
| PM-12 | Empresa revisa y cambia estatus | `empresa@demo.mx` → Postulantes → Revisar → *Entrevista* | El estatus cambia a *Entrevista* | ✅ Ejecutada |
| PM-13 | Aviso de cambio de estatus al candidato | Después de PM-12, revisar Mailtrap y *Mis postulaciones* | Llega el correo con el comentario de la empresa | ✅ Ejecutada |
| PM-14 | Inicio de sesión del administrador | `admin@btp.mx` | La barra muestra solo el menú del administrador: *Resumen, Empresas, Vacantes, Categorías, Usuarios, Reporte mensual* | ✅ Ejecutada |
| PM-15 | Aprobar empresa pendiente | *Empresas* → *Velas Luz de Tulancingo* → Aprobar | Estatus *Aprobada* y correo a la empresa | ✅ Ejecutada |
| PM-16 | Publicar vacante en revisión | *Vacantes* → *Elaboración de velas* → Publicar | Aparece en el listado público y llega correo | ✅ Ejecutada |
| PM-17 | Bloquear y desbloquear usuario | *Usuarios* → Bloquear → intentar entrar | La cuenta bloqueada no puede iniciar sesión | ✅ Ejecutada |
| PM-18 | Acceso denegado por rol | Como candidato abrir `/Admin/Panel` | Página *No tienes permiso* | ✅ Ejecutada |
| PM-19 | Diseño responsivo | Abrir BTP en el celular o con F12 → vista móvil | El menú se vuelve botón y el contenido se acomoda | ✅ Ejecutada |
| PM-20 | Comodines y máscaras de captura | En *Mi perfil* escribir `7759876543` en Teléfono, `02112003` en Fecha de nacimiento y números en Nombre; en *Datos de la empresa* escribir el RFC en minúsculas | Teléfono `775-987-6543`, fecha `02/11/2003`, el nombre no acepta números y el RFC se pasa a mayúsculas; `31/02/2026` muestra error | ✅ Ejecutada |
| PM-21 | Reporte mensual del administrador | `admin@btp.mx` → *Reporte mensual* → cambiar de mes → *Descargar Excel (CSV)* → *Imprimir / PDF* | Se ven indicadores vs mes anterior, gráfica por día y bitácora; el CSV abre en Excel con acentos | ✅ Ejecutada |

**Resumen manual:** 22 ejecutadas · 22 aprobadas · 0 pendientes.

### Pendientes fuera del alcance de esta entrega

- Desplegar BTP en un servidor con dominio público.
- Publicar la app de Google en **producción** (hoy está en modo *prueba*, con usuarios de prueba registrados), lo cual requiere el dominio público y una página de política de privacidad.
- Cambiar Mailtrap *Sandbox* por envío real de correos.

## Resumen para la presentación

| Tipo | Ejecutadas | Aprobadas | Pendientes |
|---|---|---|---|
| Pruebas unitarias automatizadas (xUnit) | 129 | 129 | 0 |
| Pruebas manuales | 22 | 22 | 0 |
