# citizen-portal-chatbot-notifications Specification

## Purpose

Proporcionar al ciudadano un espacio digital para consultar sus trámites, recibir notificaciones sobre los eventos que le afectan y obtener orientación mediante un asistente virtual, sin duplicar la identidad administrativa ni el padrón de beneficiarios.

## Requirements

---

### Requirement: Panel principal del ciudadano

El sistema SHALL mostrar al ciudadano autenticado un panel con resumen de sus inscripciones, revalidaciones, notificaciones sin leer y accesos directos; SHALL alertar cuando existan solicitudes en estado Observada que requieran subsanación; y SHALL ofrecer cierre de sesión ciudadana desde el mismo panel.

#### Scenario: Ciudadano accede al menú
- **WHEN** un ciudadano con sesión verificada (DNI + OTP) accede al menú principal
- **THEN** el sistema muestra tarjetas con el conteo de inscripciones, revalidaciones y notificaciones no leídas, las últimas novedades y accesos directos a cada trámite

#### Scenario: Alerta de solicitudes observadas
- **WHEN** el ciudadano tiene al menos una solicitud en estado Observada
- **THEN** el panel muestra una alerta visual con un enlace directo a Mis solicitudes

#### Scenario: Cierre de sesión ciudadana
- **WHEN** el ciudadano hace clic en «Cerrar sesión ciudadana»
- **THEN** el sistema elimina la cookie de sesión ciudadana y redirige al portal de inicio

---

### Requirement: Generación automática de notificaciones ciudadanas

El sistema SHALL crear una NotificacionCiudadano en cada transición de estado relevante de una solicitud; SHALL identificar al destinatario por el DNI de la solicitud; y SHALL prevenir duplicados del mismo tipo de evento sobre el mismo trámite mediante índice único filtrado.

#### Scenario: Notificación al presentar solicitud
- **WHEN** un ciudadano presenta una solicitud de inscripción o revalidación
- **THEN** el sistema crea una NotificacionCiudadano de tipo SolicitudPresentada vinculada al NumeroSeguimiento

#### Scenario: Notificación al observar solicitud
- **WHEN** el personal municipal observa una solicitud
- **THEN** el sistema crea una NotificacionCiudadano de tipo SolicitudObservada con el motivo

#### Scenario: Notificación al aprobar solicitud
- **WHEN** el personal municipal aprueba una solicitud
- **THEN** el sistema crea una NotificacionCiudadano de tipo SolicitudAprobada o RevalidacionAprobada según el tipo de trámite

#### Scenario: Notificación al rechazar solicitud
- **WHEN** el personal municipal rechaza una solicitud
- **THEN** el sistema crea una NotificacionCiudadano de tipo SolicitudRechazada

#### Scenario: Notificación al completar subsanación
- **WHEN** el ciudadano completa la subsanación de su solicitud
- **THEN** el sistema crea una NotificacionCiudadano de tipo SubsanacionRecibida

#### Scenario: No duplica notificación
- **WHEN** se intenta crear una notificación del mismo tipo y seguimiento que ya existe
- **THEN** el sistema no crea una segunda notificación (índice único filtrado protege la unicidad)

---

### Requirement: Centro de notificaciones ciudadanas

El sistema SHALL permitir al ciudadano autenticado listar sus notificaciones ordenadas por no leídas primero; SHALL permitir marcar una notificación individual como leída verificando que pertenezca al DNI de la sesión; y SHALL permitir marcar todas como leídas.

#### Scenario: Listar notificaciones propias
- **WHEN** un ciudadano con sesión activa consulta sus notificaciones
- **THEN** el sistema devuelve únicamente las notificaciones de su DNI, no leídas primero

#### Scenario: Marcar como leída — titular
- **WHEN** el ciudadano marca como leída una notificación cuyo DNI coincide con su sesión
- **THEN** el sistema registra la fecha de lectura y el sistema la muestra como leída

#### Scenario: Marcar como leída — DNI ajeno
- **WHEN** se intenta marcar como leída una notificación con un DNI diferente al de la sesión
- **THEN** el sistema rechaza la operación con NotFound y no modifica la notificación

#### Scenario: Contador en la burbuja del chatbot
- **WHEN** el ciudadano tiene notificaciones sin leer
- **THEN** la burbuja del chatbot muestra el conteo como un badge rojo

---

### Requirement: Asistente virtual (chatbot flotante)

El sistema SHALL mostrar una burbuja flotante en la esquina inferior derecha disponible en todas las páginas del portal; SHALL abrir una ventana emergente al hacer clic sin navegar a otra página; y SHALL responder preguntas frecuentes sobre inscripción, revalidación, seguimiento, subsanación y canales de atención municipal.

#### Scenario: Burbuja visible y operativa
- **WHEN** cualquier visitante carga una página del portal
- **THEN** la burbuja flotante aparece en la esquina inferior derecha con animación discreta

#### Scenario: Apertura y cierre de la ventana
- **WHEN** el visitante hace clic en la burbuja
- **THEN** la ventana emergente del chatbot se abre sin recargar la página; al hacer clic en Cerrar o Minimizar la ventana se oculta conservando el historial de conversación de la sesión

#### Scenario: Respuesta a pregunta frecuente
- **WHEN** el visitante selecciona un chip de FAQ o escribe una pregunta reconocida
- **THEN** el chatbot responde con información basada en las reglas del portal; la respuesta no inventa requisitos ni periodos no documentados

#### Scenario: Respuesta personalizada — ciudadano autenticado
- **WHEN** el ciudadano autenticado pregunta por el estado de su solicitud
- **THEN** el chatbot consulta los servicios de solo lectura y responde con el número de seguimiento y el estado actual de su trámite activo

#### Scenario: Privacidad — datos de otro ciudadano
- **WHEN** el chatbot recibe una consulta con un DNI diferente al de la sesión activa
- **THEN** el chatbot no revela información de ese DNI; responde con orientación general

#### Scenario: Pregunta desconocida
- **WHEN** el chatbot recibe una pregunta que no puede resolver
- **THEN** responde indicando que no tiene información suficiente y orienta al ciudadano a la Municipalidad Provincial de Huamanga

#### Scenario: Sin sesión activa — solo orientación general
- **WHEN** un visitante no autenticado usa el chatbot
- **THEN** el chatbot responde únicamente con información general del portal; no accede a datos personales

---

### Requirement: Seguridad de la API del portal

El sistema SHALL rechazar solicitudes a `/api/portal/*` que no tengan una sesión ciudadana válida; SHALL verificar que las notificaciones pertenezcan al DNI de la sesión antes de modificarlas; y SHALL proteger los endpoints POST con validación CSRF.

#### Scenario: Acceso sin sesión
- **WHEN** un cliente sin cookie `sesion_ciudadana` llama a un endpoint de `/api/portal/*`
- **THEN** el sistema responde con `401 Unauthorized` sin exponer datos

#### Scenario: Acceso cruzado a notificaciones
- **WHEN** se intenta marcar como leída una notificación de otro ciudadano
- **THEN** el sistema responde con `404 Not Found` sin confirmar la existencia de esa notificación
