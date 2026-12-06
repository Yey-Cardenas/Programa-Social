# Proposal

## Why

El sistema gestionaba el padrón de beneficiarios mediante procesos iniciados exclusivamente por personal municipal. Los ciudadanos carecían de un canal digital para consultar el estado de sus trámites, recibir notificaciones sobre los eventos que les afectan y obtener orientación sobre los procedimientos del portal. Esta propuesta cubre las tres carencias:

1. **Panel del ciudadano**: interfaz de inicio con resumen de solicitudes, últimas notificaciones y accesos directos.
2. **Centro de notificaciones ciudadanas**: generación automática y persistente de notificaciones por eventos del trámite (presentación, observación, aprobación, rechazo, subsanación, revalidación).
3. **Chatbot flotante**: asistente virtual disponible en todas las páginas del portal que responde preguntas frecuentes y, cuando el ciudadano está autenticado, consulta información personalizada de sus trámites mediante servicios de solo lectura.

## What Changes

- Agrega la entidad `NotificacionCiudadano` y su configuración EF Core, con índice único filtrado para prevenir duplicados por evento y trámite.
- Genera notificaciones automáticamente desde `SolicitudInscripcionService` y `SolicitudRevalidacionService` en cada transición de estado relevante.
- Implementa `INotificacionCiudadanoService` y `NotificacionCiudadanoService` para listar, contar y marcar notificaciones.
- Implementa `PortalCiudadanoApiController` con endpoints REST protegidos por sesión ciudadana (DNI + OTP).
- Rediseña la vista `Menu.cshtml` como panel principal con tarjetas de resumen, últimas notificaciones y accesos directos.
- Agrega la vista `MisNotificaciones.cshtml` con marcado de leída y marcado masivo vía AJAX.
- Implementa `ChatbotMotor` con respuestas controladas por palabras clave, FAQ y personalización cuando el ciudadano está autenticado.
- Agrega `chatbot.js` como burbuja flotante con ventana emergente, chips de FAQ y comunicación asíncrona con el backend.
- Agrega estilos del portal ciudadano y el chatbot a `site.css`.
- Genera migración `PortalCiudadanoNotificaciones` y la aplica en desarrollo.
- Agrega 12 nuevas pruebas xUnit en `PortalCiudadanoTests.cs`.

## Capabilities

### New Capabilities

- `citizen-portal-chatbot-notifications`: portal del ciudadano con panel principal, centro de notificaciones y asistente virtual.

### Modified Capabilities

- `digital-enrollment`: `SolicitudInscripcionService` y `SolicitudRevalidacionService` generan notificaciones ciudadanas en cada transición de estado relevante.

## Impact

- **Nueva entidad**: `NotificacionCiudadano` con migración `PortalCiudadanoNotificaciones`.
- **Nuevos servicios**: `NotificacionCiudadanoService`, `ChatbotMotor`, `NotificacionCiudadanoHelper` (público).
- **Nuevos controladores**: `PortalCiudadanoApiController`.
- **Nuevas vistas**: rediseño de `Menu.cshtml`, nueva `MisNotificaciones.cshtml`.
- **Nuevos archivos estáticos**: `chatbot.js`, estilos añadidos a `site.css`.
- **Modificados**: `SolicitudInscripcionService.cs`, `SolicitudRevalidacionService.cs` (ganchos de notificación), `InscripcionController.cs` (panel principal enriquecido, `MisNotificaciones`, `CerrarSesion`), `Program.cs` (registro de `INotificacionCiudadanoService`), `_Layout.cshtml` (script chatbot).
- No se modifican las 13 especificaciones OpenSpec existentes.
- No se duplica Identity ni el padrón de beneficiarios.
- No se crea un segundo DbContext.
