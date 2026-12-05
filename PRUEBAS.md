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
| 13 | **Talleres y perfil** (BTP-RN-02, RN-05) | `Unitarias/TalleresYPerfilTests.cs` | 7 | Persona de contacto obligatoria y solo letras, disponibilidad combinada (Mañana + Tarde), privacidad apagada por defecto |
| 14 | **Catálogo de talleres y perfil** (BTP-RN-17, RN-05) | `Controladores/TalleresYPerfilControllerTests.cs` | 5 | Activar/desactivar taller, no borrar talleres con historial, guardar talleres cursados, disponibilidad y privacidad |
| 15 | **Validación de archivos** (BTP-RNN-03, RI-04) | `Unitarias/ValidadorArchivosTests.cs` | 12 | Tipo real por contenido (un programa renombrado .pdf se rechaza), tamaño máximo con el motivo exacto, KB/MB |
| 16 | **Constancias y portafolio** (BTP-RN-06, RN-07, RN-18) | `Controladores/ConstanciasControllerTests.cs` | 10 | Subida pendiente de verificación, máximo 8 fotos, solo el dueño borra, verificar/rechazar con correo y motivo obligatorio, permisos para ver archivos |
| 17 | **Ofertas** (BTP-RN-08, RN-09, RN-10, RNN-06) | `Controladores/OfertasControllerTests.cs` | 10 | Filtros por tipo de puesto (Aprendiz) y horario, búsqueda por habilidad, sin resultados, pausar y reanudar |
| 18 | **Buscador de participantes** (BTP-RN-13, RN-14, RN-15, RI-06) | `Controladores/ParticipantesControllerTests.cs` | 10 | Privacidad (solo perfiles autorizados, sin retirados ni suspendidos), filtros, paginación, datos de contacto autorizados, contactar por correo |
| 19 | **Seguridad** (BTP-RNN-01, RNN-07, RNN-08) | `Unitarias/SeguridadTests.cs` | 11 | Bloqueo al tercer intento por 10 minutos, mensajes con tiempo e intentos restantes, mensaje de cuenta suspendida, inactividad de 15 minutos |
| 20 | **Moderación** (BTP-RN-19, RN-20) | `Controladores/ModeracionControllerTests.cs` | 6 | Suspender con motivo obligatorio, no suspender administradores, reactivar, retirar y restaurar perfil |
| 21 | **Exportaciones** (BTP-RI-05) | `Unitarias/ExportacionesTests.cs` | 7 | Filtros de periodo y estatus de participantes, negocios, ofertas y postulaciones; CSV con acentos y protegido contra fórmulas |
| 22 | **Notificaciones de la campanita** (BTP-RN-16) | `Controladores/NotificacionesTests.cs` | 7 | Al postularse se avisa a la empresa con enlace a la postulación, los avisos para el Centro solo llegan a administradores, no se guardan enlaces a otros sitios, abrir un aviso lo marca como leído, nadie abre avisos ajenos, *Marcar todas* solo afecta a la persona, conteo de no leídas |
| 23 | **Reglas de entrevistas y hora de México** | `Unitarias/EntrevistasReglasTests.cs` | 20 | Fecha pasada (también hoy a una hora que ya pasó), presencial sin lugar, en línea sin enlace o con enlace que no es http/https, duración de 15 a 120 minutos, solo se agenda «En revisión» o «Entrevista»; «hoy» se calcula con America/Mexico_City aunque el servidor esté en UTC |
| 24 | **EntrevistasController** | `Controladores/EntrevistasControllerTests.cs` | 17 | Agendar con correo al candidato, no permite dos entrevistas activas, en BTP el candidato no tiene acción para confirmar (solo desde COP), pedir otro horario avisa a la empresa, reprogramar y cancelar (motivo obligatorio); una empresa ajena, un candidato ajeno y el administrador no pueden ver ni modificar |
| 25 | **Integración con COP** | `Unitarias/IntegracionCopTests.cs` | 14 | Sin permiso no se manda nada; con permiso se manda el PUT con la clave y el JSON del contrato; cancelar o quitar el permiso manda DELETE; agendar no espera a COP; si COP falla queda pendiente y se reintenta con espera creciente hasta 24 h (COP simulado con un `HttpMessageHandler` falso); la página `/app-cop` para descargar o abrir COP es pública |
| 26 | **Confirmación desde COP** (regreso COP → BTP) | `Unitarias/RetornoCopTests.cs` | 10 | Con la clave de retorno y el correo del candidato se confirma, se avisa a la empresa y BTP manda a COP el PUT «Confirmada»; sin clave o con la clave de ida responde 401; correo ajeno o candidato sin permiso responde 404; entrevista cancelada responde 409; confirmar dos veces no repite el aviso; sin clave configurada responde 503 |
| | **Total** | | **294** (incluye casos de cada `[Theory]`) | |

**Resultado de la última ejecución:** 233 de 233 correctas antes del módulo de entrevistas. Con el módulo se esperan **294**; anota aquí el resultado después de correr `dotnet test`.

Además se comprobó que las pruebas **detectan errores**: al introducir a propósito dos fallos en el código (permitir postulaciones duplicadas y tratar como vencida una vacante que cierra hoy), fallaron exactamente las 2 pruebas correspondientes.

## Pruebas manuales

Última ejecución completa: **27/11/2026**, con los datos de ejemplo (`admin@btp.mx`, `empresa@demo.mx`, `candidato@demo.mx`) y una cuenta nueva de prueba (Rosa Martínez). PM-15, PM-18 y PM-23 a PM-40 se ejecutaron el **28/11/2026** con la app desde cero y las cuentas de ejemplo (`unas@demo.mx`, `jose@demo.mx` y `daniela@demo.mx` incluidas). Las capturas de evidencia de cada caso están en `Evidencias/`.

| ID | Caso de prueba | Pasos principales | Resultado esperado | Estado |
|---|---|---|---|---|
| PM-01 | Registro con correo y contraseña | Crear cuenta → *Busco empleo* → llenar datos | Entra a *Completa tu perfil* y llega correo de bienvenida | ✅ Ejecutada |
| PM-02 | Reglas de la contraseña | En *Crear cuenta* escribir `Rosa2026` y luego agregar `#` | La lista palomea cada regla; sin carácter especial no deja crear la cuenta | ✅ Ejecutada |
| PM-03 | Inicio de sesión con **Google** (usuario nuevo) | *Continuar con Google* → elegir cuenta → *Un paso más* | Cuenta creada con el nombre de Google | ✅ Ejecutada |
| PM-04 | Correo de bienvenida | Después de PM-03, revisar Mailtrap | Llega *Bienvenido a la Bolsa de Trabajo Polígono* | ✅ Ejecutada |
| PM-05 | Solicitar recuperación de contraseña | *¿Olvidaste tu contraseña?* → correo | Llega *Restablece tu contraseña de BTP* a Mailtrap | ✅ Ejecutada |
| PM-06 | Restablecer contraseña con el enlace | Abrir enlace del correo → nueva contraseña → iniciar sesión | Entra con la contraseña nueva; el enlace no se puede reutilizar | ✅ Ejecutada |
| PM-07 | Completar perfil de candidato | Llenar teléfono, colonia, escolaridad | *Tu perfil se guardó correctamente* | ✅ Ejecutada |
| PM-08 | Subir CV en PDF | Perfil → elegir PDF → guardar → *ver PDF* | Se abre el PDF; un archivo que no es PDF se rechaza | ✅ Ejecutada |
| PM-09 | Consultar vacantes disponibles | Menú *Vacantes* | Se ven solo las vacantes publicadas de los talleres | ✅ Ejecutada |
| PM-10 | Buscar y filtrar vacantes | Escribir *velas*, elegir taller o modalidad | Solo aparecen las que coinciden | ✅ Ejecutada |
| PM-11 | Postularse a una vacante | Detalle de *Barbero o barbera* → mensaje → *Postularme* | Aparece en *Mis postulaciones* como *Enviada* | ✅ Ejecutada |
| PM-12 | Aviso a la empresa por correo | Después de PM-11, revisar Mailtrap | Llega *Nueva postulación: Barbero o barbera* | ✅ Ejecutada |
| PM-13 | Empresa revisa y cambia estatus | `empresa@demo.mx` → Postulantes → Revisar → *Entrevista* | El estatus cambia a *Entrevista* | ✅ Ejecutada |
| PM-14 | Aviso de cambio de estatus al candidato | Después de PM-13, revisar Mailtrap y *Mis postulaciones* | Llega el correo con el comentario de la empresa | ✅ Ejecutada |
| PM-15 | Inicio de sesión del administrador | `admin@btp.mx` | La barra muestra solo el menú del administrador: *Resumen, Empresas, Vacantes, Talleres, Constancias, Usuarios, Reportes* | ✅ Ejecutada |
| PM-16 | Aprobar empresa pendiente | *Empresas* → *Velas Luz de Tulancingo* → Aprobar | Estatus *Aprobada* y correo a la empresa | ✅ Ejecutada |
| PM-17 | Publicar vacante en revisión | *Vacantes* → *Elaboración de velas* → Publicar | Aparece en el listado público y llega correo | ✅ Ejecutada |
| PM-18 | Suspender y reactivar usuario (BTP-RN-19) | *Usuarios* → *Suspender* → escribir motivo → intentar entrar → *Reactivar* | La cuenta suspendida no puede entrar y ve el motivo; al reactivarla vuelve a entrar | ✅ Ejecutada |
| PM-19 | Acceso denegado por rol | Como candidato abrir `/Admin/Panel` | Página *No tienes permiso* | ✅ Ejecutada |
| PM-20 | Diseño responsivo | Abrir BTP en el celular o con F12 → vista móvil | El menú se vuelve botón ☰ y el contenido se acomoda; ninguna pantalla se sale de lado (se revisaron 20 pantallas de los 3 roles a 360 px) | ✅ Ejecutada |
| PM-21 | Comodines y máscaras de captura | En *Mi perfil* escribir `7759876543` en Teléfono, `02112003` en Fecha de nacimiento y números en Nombre; en *Datos de la empresa* escribir el RFC en minúsculas | Teléfono `775-987-6543`, fecha `02/11/2003`, el nombre no acepta números y el RFC se pasa a mayúsculas; `31/02/2026` muestra error | ✅ Ejecutada |
| PM-22 | Reporte mensual del administrador | `admin@btp.mx` → *Reportes* → cambiar de mes → *Excel (CSV)* → *Descargar PDF* | Se ven indicadores vs mes anterior, gráfica por día y bitácora; el CSV abre en Excel con acentos y el PDF se descarga directo | ✅ Ejecutada |
| PM-23 | Catálogo de talleres (BTP-RN-17) | `admin@btp.mx` → *Talleres* → *Nuevo taller* «Repostería» → *Desactivar* → revisar el filtro de *Vacantes* y *Mi perfil* → *Activar* | Inactivo ya no aparece en filtros ni formularios; activo vuelve a aparecer. Un taller con historial no se puede eliminar | ✅ Ejecutada |
| PM-24 | Persona de contacto del negocio (BTP-RN-02) | `empresa@demo.mx` → *Datos de la empresa* → borrar *Persona de contacto* → Guardar; luego escribir `Luis 2`; luego `Luis Hernández` | Sin dato: «Escribe el nombre de la persona de contacto»; con números: solo letras; con nombre: se guarda y el Centro lo ve en *Empresas* | ✅ Ejecutada |
| PM-25 | Perfil del participante (BTP-RN-05) | `candidato@demo.mx` → *Mi perfil* → marcar talleres y horarios → Guardar → volver a *Mi perfil* | Los talleres y la disponibilidad quedan marcados | ✅ Ejecutada |
| PM-26 | Subir constancias (BTP-RN-06, RNN-03, RI-04) | Menú de la cuenta → *Constancias y portafolio* → elegir taller → subir un PDF; luego un `.txt` renombrado a `.pdf`; luego un archivo de más de 2 MB | El PDF queda «Pendiente de verificación»; el falso dice «El contenido del archivo no es PDF, JPG o PNG válido…»; el grande dice cuánto pesa y el máximo | ✅ Ejecutada |
| PM-27 | Portafolio de fotos (BTP-RN-07, RNN-03) | *Constancias y portafolio* → descripción + foto JPG/PNG → *Agregar foto* → borrar una; intentar una foto de más de 3 MB | La foto aparece en la galería y se puede borrar; la grande se rechaza con su motivo; con 8 fotos ya no deja subir otra | ✅ Ejecutada |
| PM-28 | Validación de constancias por el Centro (BTP-RN-18) | `admin@btp.mx` → *Constancias* → *Ver archivo* → *Verificar*; en otra, *Rechazar* sin motivo y luego con motivo; revisar Mailtrap | Sin motivo no deja rechazar; llegan los correos; el participante ve «Verificada por el Centro» o el motivo | ✅ Ejecutada |
| PM-29 | Tipo de puesto y habilidades (BTP-RN-08) | `empresa@demo.mx` → *Publicar vacante* → Tipo *Aprendiz*, habilidades y horario → el Centro la publica → abrir el detalle | El detalle muestra «Aprendiz», el horario y las habilidades | ✅ Ejecutada |
| PM-30 | Filtros nuevos de ofertas (BTP-RN-10, RNN-06) | *Vacantes* → Tipo de puesto *Aprendiz*; Horario *Fines de semana*; palabra `fade`; palabra `repostería` | Solo aparecen las que coinciden; sin coincidencias se ve «No encontramos vacantes con esos filtros» | ✅ Ejecutada |
| PM-31 | Pausar y reanudar oferta (BTP-RN-09) | *Mis vacantes* → ⏸ *Pausar* → confirmar → revisar *Vacantes* y *Postulantes* → ▶ *Reanudar* | Pausada no se ve en el listado pero conserva sus postulaciones; al reanudar vuelve a publicarse | ✅ Ejecutada |
| PM-32 | Buscador de participantes (BTP-RN-13) | `empresa@demo.mx` → *Buscar participantes* → filtrar por *Barbería* y por habilidad `gel`; entrar como `velas@demo.mx` (pendiente) | Aparecen José y María, no Daniela (perfil privado); los filtros funcionan; un negocio no aprobado ve el aviso | ✅ Ejecutada |
| PM-33 | Perfil completo para el negocio (BTP-RN-14) | En el buscador abrir a *María Fernanda López* | Se ven talleres con insignia «Verificada por el Centro», habilidades, disponibilidad, constancias verificadas y portafolio | ✅ Ejecutada |
| PM-34 | Contacto con el participante (BTP-RN-15, RI-06) | En el perfil de María: revisar el teléfono → escribir mensaje → *Contactar* → revisar Mailtrap | Solo se ve el teléfono (ella no autorizó el correo); le llega el mensaje con los datos del negocio | ✅ Ejecutada |
| PM-35 | Cuenta suspendida (BTP-RN-19, RNN-08) | `admin@btp.mx` → *Usuarios* → *Suspender* a `daniela@demo.mx` con motivo → entrar como Daniela | Ve «Tu cuenta está suspendida. Motivo: …» | ✅ Ejecutada |
| PM-36 | Retirar perfil inapropiado (BTP-RN-20) | *Usuarios* → *Retirar perfil* de `jose@demo.mx` con motivo → revisar el buscador como negocio → entrar como José → *Restaurar perfil* | Ya no aparece en el buscador; José ve el aviso con el motivo en su perfil | ✅ Ejecutada |
| PM-37 | Bloqueo por intentos fallidos (BTP-RNN-01) | Iniciar sesión como `jose@demo.mx` con contraseña incorrecta 3 veces y luego con la correcta | Avisa cuántos intentos quedan; al tercero bloquea 10 minutos y dice el tiempo restante; el Centro puede *Reactivar* | ✅ Ejecutada |
| PM-38 | Cierre por inactividad (BTP-RNN-07) | Iniciar sesión y no tocar nada 14 minutos; luego esperar 1 minuto más | A los 14 minutos aparece «Tu sesión se cerrará en 1 minuto»; a los 15 manda a *Iniciar sesión* con «Tu sesión se cerró por inactividad» (se puede usar el atajo de la consola: `localStorage.setItem('btp-ultima-actividad', Date.now()-14.5*60000)`) | ✅ Ejecutada |
| PM-39 | Conservar formularios si falla la conexión (BTP-RNN-09) | *Publicar vacante* → escribir datos → recargar; luego F12 → *Red* → *Sin conexión* → *Enviar* → volver a conectar → abrir otra vez *Publicar vacante* | Se recupera lo escrito con un aviso; nunca se guardan contraseñas ni archivos | ✅ Ejecutada |
| PM-40 | Exportaciones en Excel y PDF (BTP-RI-05) | *Reportes* → *Exportar datos* → cada tipo con periodo y estatus → *Excel (CSV)* y *PDF*; poner «Desde» después de «Hasta» | Se descargan los archivos con acentos y filtros; con fechas invertidas aparece el aviso | ✅ Ejecutada |
| PM-42 | Campanita de notificaciones (BTP-RN-16) | `candidato@demo.mx` se postula a una vacante → entrar como `empresa@demo.mx` → abrir la campana → clic en el aviso; luego cambiar el estatus de la postulación → entrar como el candidato; esperar 30 s con la página abierta mientras otra cuenta genera un aviso | La campana muestra el número de avisos sin leer; el aviso lleva a la postulación y se marca como leído; *Marcar todas como leídas* deja el contador en 0; sin recargar, el número aparece en menos de 30 s | ⏳ Pendiente |
| PM-43 | Identidad visual del Centro (BTP-RI-01) | Recorrer Inicio, *Iniciar sesión*, *Mis postulaciones*, *Mis vacantes* y *Resumen* en escritorio y con F12 → vista móvil | Encabezado guinda con franja dorada, tipografía Montserrat, iniciales y rol del usuario, botón *Salir*; en *Iniciar sesión* la franja con greca y la hoja blanca; etiquetas de estado con texto; nada se sale de lado en el celular | ⏳ Pendiente |
| PM-41 | Compatibilidad de navegadores (BTP-RI-02) | Repetir PM-01, PM-11, PM-26, PM-32 y PM-40 en **Chrome**, **Firefox** y **Edge** (en **Safari** solo si hay una Mac o un iPhone disponible) | Todo funciona y se ve igual en cada navegador | ⏳ Pendiente (Chrome ✅; faltan Firefox y Edge) |
| PM-44 | Agendar entrevista (empresa) | `empresa@demo.mx` → *Mis vacantes* → *Postulantes* → *Revisar* a un postulante «En revisión» → *Agendar entrevista* → presencial, fecha futura, lugar y notas | La entrevista queda «Programada» y la postulación pasa a «Entrevista»; el lugar trae la dirección de la empresa como texto (sin mapa en BTP); el candidato recibe correo y aviso en la campanita con fecha y hora de Tulancingo | ⏳ Pendiente |
| PM-45 | Validaciones del formulario de entrevista | En *Agendar entrevista*: fecha de ayer; hoy a una hora que ya pasó; presencial sin lugar; en línea sin enlace; enlace `ftp://…`; duración 10 | Cada caso muestra su mensaje junto al campo y no se guarda nada | ⏳ Pendiente |
| PM-46 | Una sola entrevista activa | Con una entrevista «Programada», volver a abrir `/Entrevistas/Agendar?postulacionId=…` | Avisa «Esta postulación ya tiene una entrevista activa» y regresa a la postulación | ⏳ Pendiente |
| PM-47 | La asistencia se confirma solo en COP | Entrar como el candidato → *Mis postulaciones* (con y sin el permiso de COP activado) | No hay botón para confirmar en BTP; aparece el aviso de confirmar desde la app COP (y, sin permiso, cómo activarlo en *Mi perfil*); sí aparece *Pedir otro horario* | ⏳ Pendiente |
| PM-48 | Pedir otro horario y reprogramar | Candidato → *Pedir otro horario* sin motivo y luego con motivo → empresa → *Reprogramar* con hora nueva y motivo | Sin motivo no deja; con motivo la empresa lo ve en *Revisar* y en el formulario; al reprogramar vuelve a «Programada» y el candidato recibe los datos nuevos | ⏳ Pendiente |
| PM-49 | Cancelar entrevista | Empresa → *Cancelar entrevista* sin motivo y luego con motivo | Sin motivo no deja; con motivo queda «Cancelada», el candidato recibe el motivo por correo y ya se puede agendar otra | ⏳ Pendiente |
| PM-50 | Privacidad de la entrevista | Copiar la dirección `/Postulaciones/Entrevista/{id}` y abrirla con otra empresa (`unas@demo.mx`), otro candidato (`jose@demo.mx`) y el administrador | A los tres les responde «no encontrada»; el candidato y la empresa de la entrevista sí la ven | ⏳ Pendiente |
| PM-51 | Permiso para mostrar entrevistas en COP | Candidato → *Mi perfil* → revisar la casilla «Mostrar mis entrevistas en la app COP del Centro» → activarla → *Guardar perfil* → `admin@btp.mx` → *Integración con COP* → entrar a COP con el mismo correo | La casilla viene apagada, explica qué se comparte y muestra el correo de la cuenta; el envío pasa por la cola y la entrevista aparece en COP (solo lectura), con «Cómo llegar» que abre Google Maps en la dirección si es presencial; el administrador solo ve conteos | ⏳ Pendiente |
| PM-52 | Quitar el permiso o cancelar | Con el permiso activo: cancelar una entrevista; en otra, desactivar la casilla y guardar | La entrevista cancelada y las del permiso quitado desaparecen de COP | ⏳ Pendiente |
| PM-53 | COP dormido o con error | Con COP dormido (más de 15 minutos sin uso) agendar una entrevista de un candidato con permiso → *Integración con COP* → *Reintentar ahora* | Agendar responde de inmediato; la pantalla muestra el envío pendiente y el último error (sin datos de la entrevista); al despertar COP se manda solo o con *Reintentar ahora* | ⏳ Pendiente |
| PM-55 | Confirmar asistencia desde COP | Candidato con permiso y una entrevista «Programada» → en la app COP tocar *Confirmar asistencia* → entrar a BTP como el candidato y como la empresa → *Integración con COP* | COP muestra «Asistencia confirmada»; en BTP queda «Confirmada» («Confirmaste desde la app COP» para el candidato), la empresa recibe correo y aviso; el contador de confirmaciones desde COP sube en 1 | ⏳ Pendiente |
| PM-56 | Enlaces entre BTP y COP | En BTP: *Inicio* → *Conoce la app COP*; el pie de página; el aviso de *Mis postulaciones* y *Mi perfil* → página `/app-cop` → *Descargar APK* y *Abrir COP Web*. En COP: el botón «Bolsa de Trabajo (BTP)» | Todos llevan a `/app-cop`; el APK se descarga desde GitHub Releases de COP y COP Web abre en otra pestaña; desde COP se abre BTP | ⏳ Pendiente |
| PM-57 | Modo oscuro | Botón de luna del encabezado (también en *Iniciar sesión*) → recorrer Inicio, Vacantes, Mis postulaciones, el formulario de entrevista, Admin → Reportes → recargar la página y abrir otra pestaña → volver a modo claro | Fondos oscuros y textos legibles en todas las pantallas (títulos en rosa, enlaces en dorado claro, etiquetas de estado con su color); el botón cambia a sol; la elección se recuerda al recargar y no parpadea; si nunca se eligió, sigue el tema del sistema | ⏳ Pendiente |
| PM-58 | Ver contraseña | En *Iniciar sesión*, *Crear cuenta* y *Restablecer contraseña*: escribir una contraseña → botón de ojo → otra vez → enviar el formulario | El ojo muestra la contraseña y cambia a ojo tachado; al volver a pulsarlo se oculta; al enviar se oculta sola; se puede usar con el teclado (Tab y Enter) y el lector de pantalla dice «Mostrar contraseña» / «Ocultar contraseña» | ⏳ Pendiente |
| PM-54 | Enlace «Ver en BTP» desde COP | Abrir en una ventana privada el enlace `urlBtp` que muestra COP | Pide iniciar sesión y después muestra la entrevista al candidato, con el aviso de confirmar desde COP y *Pedir otro horario* | ⏳ Pendiente |

**Resumen manual:** 58 casos · 40 ejecutados y aprobados · 18 pendientes (PM-41: ya se revisó en Chrome, faltan Firefox y Edge; PM-42 y PM-43: funciones nuevas del 30/11/2026; PM-44 a PM-56: módulo de entrevistas e integración con COP del 04/12/2026; PM-57 y PM-58: modo oscuro y ver contraseña, falta ejecutarlas con evidencia).

## Trazabilidad de requerimientos (IEEE 830)

| Requerimiento | Casos manuales | Pruebas unitarias |
|---|---|---|
| BTP-RN-01 Registro | PM-01, PM-02 | `ComodinesTests`, `ValidacionModelosTests` |
| BTP-RN-02 Registro del negocio | PM-24 | `TalleresYPerfilTests` |
| BTP-RN-03 Inicio de sesión con Google | PM-03 | — (depende de Google) |
| BTP-RN-04 Recuperar contraseña | PM-05, PM-06 | `CorreoTests` |
| BTP-RN-05 Perfil del participante | PM-25 | `TalleresYPerfilTests`, `TalleresYPerfilControllerTests` |
| BTP-RN-06 Constancias | PM-26 | `ValidadorArchivosTests`, `ConstanciasControllerTests` |
| BTP-RN-07 Portafolio | PM-27 | `ConstanciasControllerTests` |
| BTP-RN-08 Ofertas (tipo de puesto y habilidades) | PM-29 | `OfertasControllerTests` |
| BTP-RN-09 Pausar ofertas | PM-31 | `OfertasControllerTests`, `VacantesControllerTests` |
| BTP-RN-10 Buscar y filtrar ofertas | PM-09, PM-10, PM-30 | `OfertasControllerTests`, `VacantesControllerTests` |
| BTP-RN-11 Postularse | PM-11 | `PostulacionesControllerTests` |
| BTP-RN-12 Seguimiento de postulaciones | PM-13 | `PostulacionesControllerTests` |
| BTP-RN-13 Buscador de participantes | PM-32 | `ParticipantesControllerTests` |
| BTP-RN-14 Perfil completo para negocios | PM-33 | `ParticipantesControllerTests` |
| BTP-RN-15 Contacto con el participante | PM-34 | `ParticipantesControllerTests` |
| BTP-RN-16 Avisos por correo y en la campanita | PM-14, PM-42 | `CorreoTests`, `PostulacionesControllerTests`, `NotificacionesTests` |
| BTP-RN-17 Catálogo de talleres | PM-23 | `TalleresYPerfilControllerTests` |
| BTP-RN-18 Validación de constancias | PM-28 | `ConstanciasControllerTests` |
| BTP-RN-19 Suspender cuentas | PM-18, PM-35 | `ModeracionControllerTests`, `SeguridadTests` |
| BTP-RN-20 Retirar perfiles | PM-36 | `ModeracionControllerTests`, `ParticipantesControllerTests` |
| BTP-RNN-01 Bloqueo por intentos | PM-37 | `SeguridadTests` |
| BTP-RNN-03 Formatos y tamaños de archivo | PM-26, PM-27 | `ValidadorArchivosTests` |
| BTP-RNN-04 Validación con mensajes claros | PM-21 | `ComodinesTests`, `ValidadorArchivosTests` |
| BTP-RNN-05 Moderación de empresas y vacantes | PM-16, PM-17 | `AdminControllersTests` |
| BTP-RNN-06 Aviso sin resultados | PM-30 | `OfertasControllerTests` |
| BTP-RNN-07 Cierre por inactividad | PM-38 | `SeguridadTests` |
| BTP-RNN-08 Mensaje de cuenta suspendida | PM-35 | `SeguridadTests`, `ModeracionControllerTests` |
| BTP-RNN-09 Conservar formularios | PM-39 | — (se prueba en el navegador) |
| BTP-RI-01 Diseño responsivo e identidad visual | PM-20, PM-43 | — |
| BTP-RI-02 Navegadores | PM-41 | — |
| BTP-RI-03 Servicio de correo | PM-14 | `CorreoTests` |
| BTP-RI-04 Subida de archivos | PM-26, PM-27 | `ValidadorArchivosTests` |
| BTP-RI-05 Reportes en PDF y Excel | PM-22, PM-40 | `ReportesTests`, `ExportacionesTests` |
| BTP-RI-06 Datos de contacto autorizados | PM-34 | `ParticipantesControllerTests` |
| Módulo de entrevistas e integración con COP | PM-44 a PM-56 | `EntrevistasReglasTests`, `EntrevistasControllerTests`, `IntegracionCopTests`, `RetornoCopTests` |

> Los requerimientos que no aparecen (por ejemplo BTP-RNN-02) no venían en la lista de pendientes ni tenían caso de prueba; agréguenlos aquí con su caso cuando revisen el documento IEEE 830.

### Pendientes fuera del alcance de esta entrega

- Desplegar BTP en un servidor con dominio público.
- Publicar la app de Google en **producción** (hoy está en modo *prueba*, con usuarios de prueba registrados), lo cual requiere el dominio público y una página de política de privacidad.
- Cambiar Mailtrap *Sandbox* por envío real de correos.

## Resumen para la presentación

| Tipo | Ejecutadas | Aprobadas | Pendientes |
|---|---|---|---|
| Pruebas unitarias automatizadas (xUnit) | 214 | 214 | 0 |
| Pruebas manuales | 40 | 40 | 18 |
