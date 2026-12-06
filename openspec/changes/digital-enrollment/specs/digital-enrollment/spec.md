# digital-enrollment Specification

## Purpose

Permitir a los ciudadanos presentar solicitudes digitales de inscripción como nuevos beneficiarios y de revalidación de un beneficiario existente, conservando al personal municipal como único actor que puede modificar el padrón o aprobar revalidaciones.

## Requirements

---

### Requirement: Acceder al portal mediante DNI y OTP

El sistema SHALL crear una sesión ciudadana independiente de ASP.NET Core Identity cuando el ciudadano proporcione un DNI de ocho dígitos; SHALL enviar un código OTP al canal configurado; SHALL almacenar únicamente el hash HMACSHA256 del código en la base de datos; y SHALL marcar la sesión como verificada cuando el ciudadano ingrese el código correcto antes de su vencimiento.

#### Scenario: Ingreso de DNI y envío de OTP
- **WHEN** un ciudadano ingresa un DNI de ocho dígitos en el portal
- **THEN** el sistema crea una `SesionCiudadana` con un token UUID, calcula el hash HMACSHA256 del código OTP generado, almacena el hash y la fecha de expiración, y devuelve la misma respuesta informativa independientemente de si el DNI existe en el padrón

#### Scenario: Verificación OTP correcta antes del vencimiento
- **WHEN** el ciudadano ingresa el código OTP correcto y la sesión no está vencida ni invalidada
- **THEN** el sistema marca `SesionCiudadana.Verificada = true` e invalida el código para evitar su reutilización

#### Scenario: OTP incorrecto
- **WHEN** el ciudadano ingresa un código OTP incorrecto
- **THEN** el sistema incrementa `IntentosFallidos` y rechaza el acceso sin revelar el código correcto

#### Scenario: OTP vencido
- **WHEN** `OtpExpiracion` es anterior al momento de la verificación
- **THEN** el sistema rechaza el código con independencia de su valor y no incrementa `IntentosFallidos`

#### Scenario: Sesión bloqueada por intentos fallidos
- **WHEN** `IntentosFallidos` alcanza el máximo configurado (`Otp:MaxIntentosFallidos`, default 5)
- **THEN** el sistema marca `SesionCiudadana.Invalidada = true` y rechaza cualquier intento posterior hasta que el ciudadano reinicie el proceso desde el ingreso de DNI

#### Scenario: Reutilización de código OTP ya verificado
- **WHEN** el ciudadano intenta usar un código OTP que ya fue verificado correctamente
- **THEN** el sistema rechaza el intento porque la sesión ya fue marcada como verificada y el código fue invalidado

#### Scenario: Respuesta uniforme ante cualquier DNI
- **WHEN** el ciudadano ingresa cualquier DNI de ocho dígitos, ya sea registrado en el padrón o no
- **THEN** el sistema devuelve la misma respuesta informativa sin revelar si ese DNI corresponde a un beneficiario activo

#### Scenario: Sesión de ciudadano sin roles administrativos
- **WHEN** existe una `SesionCiudadana` verificada
- **THEN** el sistema no otorga al ciudadano ningún rol Identity ni acceso a funciones del personal municipal

---

### Requirement: Presentar solicitud de inscripción

El sistema SHALL permitir a un ciudadano con sesión verificada presentar una solicitud de inscripción como nuevo beneficiario; SHALL crear la solicitud en estado `Presentada` con un número de seguimiento UUID único; y SHALL delegar el alta definitiva en el padrón a `BeneficiarioService.RegistrarAsync` únicamente cuando el personal municipal apruebe la solicitud.

#### Scenario: Presentación de inscripción válida
- **WHEN** un ciudadano con sesión verificada envía datos personales válidos y los documentos requeridos
- **THEN** el sistema crea una `SolicitudInscripcion` en estado `Presentada` con un `NumeroSeguimiento` único, persiste los documentos fuera de `wwwroot` con nombres UUID, crea un registro en `BitacoraInscripcionDigital` y devuelve el número de seguimiento al ciudadano

#### Scenario: Solicitud activa ya existente para el mismo DNI
- **WHEN** el ciudadano intenta presentar una inscripción y ya existe una `SolicitudInscripcion` con estado `Presentada`, `Observada` o `EnSubsanacion` para el mismo DNI
- **THEN** el sistema no crea una nueva solicitud y redirecciona al ciudadano al seguimiento de la solicitud existente

#### Scenario: Solicitudes concurrentes para el mismo DNI
- **WHEN** dos solicitudes de inscripción para el mismo DNI se presentan de forma simultánea
- **THEN** el índice único filtrado sobre `(Dni)` para estados activos garantiza que únicamente una persiste y la otra recibe un error de conflicto

#### Scenario: DNI inválido en el formulario
- **WHEN** el ciudadano envía un DNI que no contiene exactamente ocho dígitos numéricos
- **THEN** el sistema rechaza el formulario con un mensaje de validación y no crea la solicitud

#### Scenario: Sesión ciudadana no verificada o expirada
- **WHEN** el ciudadano intenta presentar una solicitud sin sesión verificada activa
- **THEN** el sistema redirige al inicio del proceso de identificación sin exponer datos de otras solicitudes

---

### Requirement: Presentar solicitud de revalidación

El sistema SHALL permitir a un ciudadano con sesión verificada presentar una solicitud de revalidación vinculada al beneficiario activo identificado por el DNI de la sesión; SHALL almacenar el `BeneficiarioId` del padrón, no el identificador del ciclo `RevalidacionBeneficiario`; y SHALL delegar la aprobación de la revalidación a `RevalidacionService.RevalidarAsync` únicamente cuando el personal municipal apruebe la solicitud.

#### Scenario: Presentación de revalidación para beneficiario activo
- **WHEN** un ciudadano con sesión verificada presenta una solicitud de revalidación y existe un `Beneficiario` activo con el DNI de la sesión
- **THEN** el sistema crea una `SolicitudRevalidacion` en estado `Presentada` vinculada al `BeneficiarioId`, genera el número de seguimiento y registra la acción en `BitacoraInscripcionDigital`

#### Scenario: DNI sin beneficiario activo en el padrón
- **WHEN** el ciudadano intenta presentar una solicitud de revalidación y no existe ningún `Beneficiario` activo con ese DNI
- **THEN** el sistema informa que no encontró un beneficiario activo con ese DNI sin revelar si existe un registro inactivo

#### Scenario: Solicitud de revalidación activa ya existente
- **WHEN** ya existe una `SolicitudRevalidacion` con estado `Presentada`, `Observada` o `EnSubsanacion` para el mismo `BeneficiarioId`
- **THEN** el sistema no crea una nueva solicitud y redirecciona al ciudadano al seguimiento de la solicitud existente

#### Scenario: Solicitudes concurrentes para el mismo beneficiario
- **WHEN** dos solicitudes de revalidación para el mismo `BeneficiarioId` se presentan de forma simultánea
- **THEN** el índice único filtrado sobre `(BeneficiarioId)` para estados activos garantiza que únicamente una persiste

#### Scenario: El ciudadano propone cambios de datos en la revalidación
- **WHEN** el ciudadano declara cambios en sus datos al presentar la solicitud de revalidación
- **THEN** el sistema almacena los cambios propuestos en `SolicitudRevalidacion.DatosActualizados` como propuesta; los datos del padrón no se modifican hasta que el personal municipal tome una decisión explícita

---

### Requirement: Gestionar documentos adjuntos

El sistema SHALL almacenar los archivos adjuntos fuera del árbol público de la aplicación web con nombres UUID en disco; SHALL validar cada archivo mediante sus magic numbers antes de persistirlo; y SHALL restringir el acceso de descarga a usuarios con sesión ciudadana verificada vinculada a esa solicitud o a personal municipal autenticado con alcance sobre esa solicitud.

#### Scenario: Archivo PDF válido adjuntado
- **WHEN** el ciudadano adjunta un archivo cuyo encabezado comienza con `%PDF` (`25 50 44 46`) y cuyo tamaño no supera el límite configurado
- **THEN** el sistema crea un `DocumentoAdjunto` en estado `Cargado` con nombre UUID en disco y conserva el nombre original en la base de datos

#### Scenario: Archivo con encabezado de tipo no permitido
- **WHEN** el ciudadano adjunta un archivo cuyo encabezado no coincide con ningún tipo permitido (PDF, JPEG o PNG)
- **THEN** el sistema rechaza el archivo con un mensaje de error y no lo persiste en disco

#### Scenario: Archivo mayor al límite configurado
- **WHEN** el ciudadano adjunta un archivo cuyo tamaño supera `Documentos:TamanioMaximoMb`
- **THEN** el sistema rechaza el archivo y no lo persiste en disco

#### Scenario: Límite de documentos por solicitud superado
- **WHEN** el ciudadano intenta adjuntar más documentos que los permitidos por `Documentos:MaxPorSolicitud`
- **THEN** el sistema rechaza el documento adicional sin eliminar los ya adjuntados

#### Scenario: Acceso de descarga por ciudadano con sesión activa vinculada
- **WHEN** un ciudadano con sesión verificada solicita descargar un documento de una solicitud cuyo DNI coincide con el de la sesión
- **THEN** el sistema sirve el archivo desde la ruta privada usando el `TipoContenido` almacenado en la base de datos

#### Scenario: Acceso de descarga por URL pública
- **WHEN** cualquier agente solicita una URL pública con la ruta física de un documento
- **THEN** el sistema no expone el archivo porque los documentos no se almacenan bajo `wwwroot`

#### Scenario: Intento de acceso a documento de otra solicitud
- **WHEN** un ciudadano con sesión verificada solicita un documento que pertenece a una solicitud con un DNI distinto al de su sesión
- **THEN** el sistema responde como recurso no encontrado sin revelar que el documento existe

#### Scenario: Documento rechazado por el personal y reemplazado por el ciudadano
- **WHEN** un documento está en estado `Rechazado` y el ciudadano en estado `EnSubsanacion` adjunta una nueva versión del mismo tipo
- **THEN** el sistema crea un nuevo `DocumentoAdjunto` en estado `Cargado` y marca el documento anterior como `Reemplazado`

---

### Requirement: Revisar solicitudes como personal municipal

El sistema SHALL permitir a usuarios con rol `PersonalSubGerencia` o `DirigenteComite` consultar la bandeja de solicitudes activas; SHALL permitir consultar el expediente completo de una solicitud; y SHALL registrar en `BitacoraInscripcionDigital` cada decisión de observación, aprobación o rechazo con el identificador del usuario responsable, la fecha UTC y la justificación cuando corresponda.

#### Scenario: Consultar bandeja de solicitudes
- **WHEN** un usuario autenticado con rol autorizado solicita la bandeja de solicitudes
- **THEN** el sistema devuelve la lista de solicitudes activas con su tipo, estado, DNI parcialmente enmascarado y fecha de presentación

#### Scenario: Consultar expediente de una solicitud
- **WHEN** un usuario autenticado autorizado solicita el expediente de una solicitud dentro de su alcance
- **THEN** el sistema devuelve los datos de la solicitud, el estado de cada documento y el historial de la `BitacoraInscripcionDigital`

#### Scenario: Aprobar solicitud de inscripción
- **WHEN** personal municipal aprueba una `SolicitudInscripcion` en estado `Presentada` o `Subsanada`
- **THEN** el sistema llama a `BeneficiarioService.RegistrarAsync` con el motivo `"Alta por solicitud digital #{Id}"`; si el registro es exitoso, cambia el estado a `Aprobada`, almacena `BeneficiarioAprobadoId` y registra en `BitacoraInscripcionDigital`

#### Scenario: Aprobación de inscripción cuando el DNI ya tiene inscripción activa
- **WHEN** personal municipal aprueba una `SolicitudInscripcion` y `BeneficiarioService.RegistrarAsync` devuelve `false` porque el DNI ya tiene inscripción activa
- **THEN** el sistema no cambia el estado a `Aprobada`, registra el motivo técnico y pone la solicitud en estado `Observada` para que el personal decida

#### Scenario: Aprobar solicitud de revalidación
- **WHEN** personal municipal aprueba una `SolicitudRevalidacion` en estado `Presentada` o `Subsanada`
- **THEN** el sistema llama a `RevalidacionService.RevalidarAsync` con el `usuarioId` del personal revisor; si el resultado es `true`, cambia el estado a `Aprobada` y registra en `BitacoraInscripcionDigital`

#### Scenario: Aprobación de revalidación cuando el ciclo ya no está disponible
- **WHEN** personal municipal aprueba una `SolicitudRevalidacion` y `RevalidacionService.RevalidarAsync` devuelve `false`
- **THEN** el sistema no cambia el estado a `Aprobada`, registra el motivo técnico y pone la solicitud en estado `Observada`

#### Scenario: Observar solicitud con motivo
- **WHEN** personal municipal observa una solicitud en estado `Presentada` o `Subsanada` y proporciona un motivo
- **THEN** el sistema cambia el estado a `Observada`, almacena el motivo en `MotivoObservacion` y registra en `BitacoraInscripcionDigital`

#### Scenario: Rechazar solicitud con motivo
- **WHEN** personal municipal rechaza una solicitud y proporciona un motivo
- **THEN** el sistema cambia el estado a `Rechazada`, almacena el motivo en `MotivoRechazo` y registra en `BitacoraInscripcionDigital`; el estado `Rechazada` es terminal

#### Scenario: Acceso fuera del alcance del dirigente
- **WHEN** un `DirigenteComite` intenta consultar o resolver una solicitud cuyo `ComiteId` no coincide con el de su cuenta
- **THEN** el sistema responde como recurso no encontrado sin revelar la solicitud

---

### Requirement: Subsanar observaciones

El sistema SHALL permitir al ciudadano con sesión verificada abrir una solicitud en estado `Observada` para corregirla; SHALL actualizar documentos rechazados durante la subsanación; y SHALL cambiar el estado a `Subsanada` al completar.

#### Scenario: Ciudadano abre solicitud observada para subsanar
- **WHEN** un ciudadano con sesión verificada vinculada a la solicitud solicita subsanar una `SolicitudInscripcion` u `SolicitudRevalidacion` en estado `Observada`
- **THEN** el sistema cambia el estado a `EnSubsanacion` y permite al ciudadano modificar documentos rechazados

#### Scenario: Ciudadano completa la subsanación
- **WHEN** el ciudadano confirma que completó la subsanación
- **THEN** el sistema cambia el estado a `Subsanada` y registra la acción en `BitacoraInscripcionDigital`

#### Scenario: Intento de subsanación sobre solicitud no observada
- **WHEN** el ciudadano intenta iniciar la subsanación sobre una solicitud que no está en estado `Observada`
- **THEN** el sistema rechaza la operación y no cambia el estado

---

### Requirement: Consultar seguimiento de solicitud

El sistema SHALL permitir consultar el estado de una solicitud mediante el número de seguimiento; SHALL devolver únicamente información de estado, fechas y resultado sin exponer datos personales completos en la respuesta pública; y SHALL requerir sesión ciudadana verificada para acceder al detalle completo.

#### Scenario: Consulta pública por número de seguimiento
- **WHEN** cualquier agente solicita el estado de una solicitud con un número de seguimiento válido
- **THEN** el sistema devuelve el tipo de trámite, el estado actual, la fecha de presentación y, si está resuelto, la fecha y el resultado; no incluye DNI completo, nombre ni documentos

#### Scenario: Consulta de detalle por ciudadano con sesión activa
- **WHEN** un ciudadano con sesión verificada solicita el detalle de una solicitud cuyo DNI coincide con el de la sesión
- **THEN** el sistema devuelve los datos completos de la solicitud y el estado de cada documento adjunto

#### Scenario: Número de seguimiento inexistente
- **WHEN** se consulta un número de seguimiento que no corresponde a ninguna solicitud
- **THEN** el sistema responde como recurso no encontrado sin revelar información sobre otros seguimientos

---

### Requirement: Registrar auditoría del proceso de solicitudes

El sistema SHALL registrar en `BitacoraInscripcionDigital` toda transición de estado de una solicitud con el tipo de solicitud, el identificador de la solicitud, el estado anterior, el estado nuevo, el actor responsable, el tipo de actor y la fecha UTC.

#### Scenario: Presentación registrada en bitácora
- **WHEN** se crea una solicitud en estado `Presentada`
- **THEN** el sistema registra en `BitacoraInscripcionDigital` la transición desde `null` a `Presentada`, el token de sesión ciudadana como actor y la IP de origen

#### Scenario: Decisión municipal registrada en bitácora
- **WHEN** personal municipal aprueba, rechaza u observa una solicitud
- **THEN** el sistema registra el `UsuarioId` de Identity del personal, el tipo de actor `PersonalMunicipal`, el estado anterior, el estado nuevo y la fecha UTC

#### Scenario: Subsanación ciudadana registrada en bitácora
- **WHEN** el ciudadano inicia o completa una subsanación
- **THEN** el sistema registra la transición correspondiente con el token de sesión como actor y la IP de origen

#### Scenario: Bitácora no confundida con HistorialCambio
- **WHEN** personal municipal aprueba una `SolicitudInscripcion` y `BeneficiarioService.RegistrarAsync` crea el beneficiario
- **THEN** el `HistorialCambio` del padrón lo genera `BeneficiarioService` internamente; `BitacoraInscripcionDigital` registra la decisión de aprobación; los dos registros son independientes y no se duplican

---

### Requirement: Notificar eventos del trámite

El sistema SHALL utilizar la infraestructura existente de `INotificador` para informar al ciudadano sobre eventos relevantes del trámite; no SHALL acoplarse a ningún proveedor de mensajería concreto.

#### Scenario: Notificación al presentar solicitud
- **WHEN** se crea una `SolicitudInscripcion` o `SolicitudRevalidacion` en estado `Presentada`
- **THEN** el sistema invoca `INotificador` para confirmar la recepción al teléfono registrado en la solicitud si está disponible

#### Scenario: Notificación al resolver solicitud
- **WHEN** una solicitud cambia a estado `Aprobada` o `Rechazada`
- **THEN** el sistema invoca `INotificador` para informar el resultado al teléfono registrado en la solicitud si está disponible

#### Scenario: Notificación al observar solicitud
- **WHEN** una solicitud cambia a estado `Observada`
- **THEN** el sistema invoca `INotificador` para indicar al ciudadano que debe subsanar su solicitud

#### Scenario: Fallo del notificador
- **WHEN** `INotificador` lanza una excepción o devuelve un resultado fallido
- **THEN** el sistema registra el error en el log pero no revierte la transición de estado de la solicitud; la notificación fallida no bloquea el proceso

#### Scenario: Teléfono no disponible
- **WHEN** la solicitud no tiene teléfono registrado
- **THEN** el sistema omite la invocación de `INotificador` sin generar error

---

### Requirement: Gestionar el ciclo de vida de las sesiones ciudadanas

El sistema SHALL invalidar las sesiones ciudadanas expiradas mediante una tarea periódica de limpieza y SHALL garantizar que una sesión expirada no permita ninguna acción.

#### Scenario: Acción con sesión expirada
- **WHEN** el ciudadano realiza cualquier acción con una cookie de sesión cuyo `SesionCiudadana` tiene `UltimaActividadUtc` anterior al límite de vida configurado
- **THEN** el sistema rechaza la acción y redirige al inicio del proceso de identificación

#### Scenario: Limpieza de sesiones expiradas
- **WHEN** la tarea periódica de limpieza se ejecuta
- **THEN** el sistema elimina o invalida las `SesionCiudadana` cuya `OtpExpiracion` supera el margen de conservación configurado y que no están vinculadas a solicitudes activas

---

### Requirement: Respetar los estados y transiciones permitidas

El sistema SHALL rechazar cualquier transición de estado no contemplada en la máquina de estados aprobada y SHALL registrar en `BitacoraInscripcionDigital` únicamente las transiciones que el sistema ejecute.

#### Scenario: Transición permitida ejecutada
- **WHEN** un actor autorizado solicita una transición válida según la matriz de transiciones
- **THEN** el sistema ejecuta la transición, actualiza el estado y registra en `BitacoraInscripcionDigital`

#### Scenario: Transición prohibida intentada
- **WHEN** cualquier actor intenta cambiar el estado de una solicitud `Aprobada` o `Rechazada`
- **THEN** el sistema rechaza la operación y no modifica el estado

#### Scenario: Transición de estado sin justificación cuando es requerida
- **WHEN** personal municipal intenta observar o rechazar una solicitud sin proporcionar motivo
- **THEN** el sistema rechaza la operación y solicita el motivo sin cambiar el estado

#### Scenario: Transición de Observada a EnSubsanacion solo por el ciudadano
- **WHEN** el sistema recibe una solicitud de subsanación con sesión ciudadana verificada vinculada a la solicitud
- **THEN** el sistema ejecuta la transición; ningún actor diferente al ciudadano puede iniciar esta transición
