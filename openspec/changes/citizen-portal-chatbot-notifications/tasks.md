# Tasks

## 1. Entidad y persistencia

- [x] 1.1 (InscripcionDigital, RF-15/RF-16) Crear entidad `NotificacionCiudadano` con campos `Dni`, `Titulo`, `Mensaje`, `Tipo`, `SolicitudTipo`, `NumeroSeguimiento`, `Leida`, `FechaCreacionUtc`, `FechaLecturaUtc`; registrar en `AppDbContext` con índice único filtrado para prevenir duplicados.
- [x] 1.2 (InscripcionDigital) Generar migración `PortalCiudadanoNotificaciones` y aplicarla en desarrollo (`dotnet ef database update`).

## 2. Generación automática de notificaciones

- [x] 2.1 (InscripcionDigital, RF-15) Implementar `NotificacionCiudadanoHelper.RegistrarAsync` como utilidad estática; agregar ganchos en `SolicitudInscripcionService` para los eventos: Presentada, Observada, Aprobada, Rechazada y SubsanacionRecibida.
- [x] 2.2 (InscripcionDigital, RF-16) Agregar ganchos en `SolicitudRevalidacionService` para los eventos: Presentada, Aprobada, Observada.

## 3. Servicio de notificaciones ciudadanas

- [x] 3.1 (InscripcionDigital) Implementar `INotificacionCiudadanoService` y `NotificacionCiudadanoService` con `ListarPorDniAsync`, `ContarNoLeidasAsync`, `MarcarLeidaAsync` (con verificación de titularidad), `MarcarTodasLeidasAsync` y `UltimasAsync`; registrar en `Program.cs`.

## 4. API interna del portal

- [x] 4.1 (InscripcionDigital) Implementar `PortalCiudadanoApiController` con endpoints: `GET /api/portal/notificaciones`, `GET /api/portal/notificaciones/conteo`, `POST /api/portal/notificaciones/{id}/leer`, `POST /api/portal/notificaciones/leer-todas`, `POST /api/portal/chatbot/mensaje`; todos verifican sesión ciudadana por cookie.

## 5. Motor del chatbot

- [x] 5.1 (InscripcionDigital) Implementar `ChatbotMotor` con respuestas por palabras clave para FAQ general y respuestas personalizadas cuando el ciudadano está autenticado; añadir modelo `ChatbotContexto` en `InscripcionDigital/Models`.

## 6. Vistas y frontend

- [x] 6.1 (InscripcionDigital) Rediseñar `Views/Inscripcion/Menu.cshtml` como panel principal con tarjetas de resumen (inscripciones, revalidaciones, notificaciones, seguimiento), alertas de pendientes, accesos directos y últimas notificaciones.
- [x] 6.2 (InscripcionDigital) Crear `Views/Inscripcion/MisNotificaciones.cshtml` con lista completa, marcado individual y masivo vía AJAX, badge de no leídas.
- [x] 6.3 (InscripcionDigital) Agregar acción `CerrarSesion` (POST) a `InscripcionController` para cierre limpio de la cookie ciudadana.

## 7. CSS y JavaScript

- [x] 7.1 Agregar estilos del portal ciudadano (`.portal-layout`, `.portal-card`, `.portal-action-card`) a `wwwroot/css/site.css`.
- [x] 7.2 Agregar estilos del chatbot flotante (`#chatbot-bubble`, `#chatbot-window`, `.chat-msg`, `.faq-chip`) a `wwwroot/css/site.css`.
- [x] 7.3 Crear `wwwroot/js/chatbot.js` con burbuja flotante, ventana emergente, chips de FAQ, envío asíncrono, indicador de escritura, contador de notificaciones y manejo de errores.
- [x] 7.4 Incluir `chatbot.js` en `Views/Shared/_Layout.cshtml`.

## 8. Pruebas

- [x] 8.1 (InscripcionDigital) Crear `Proyecto.Tests/PortalCiudadanoTests.cs` con 12 pruebas: generación de notificación al presentar, observar y aprobar; no duplicación (índice único); `NotificacionCiudadanoService` listar/marcar/marcarTodas; rechazo de DNI ajeno; `ChatbotMotor` FAQ, personalizado, pregunta desconocida, privacidad, conteo de notificaciones.
- [x] 8.2 Verificar que las 75 pruebas preexistentes siguen aprobando (resultado: **87/87** pruebas aprobadas en total).

## Workflow follow-up

- Implementar `INotificador` real (SMS/WhatsApp) para que el OTP llegue al ciudadano en producción (CF-01).
- Integrar proveedor de IA para segunda etapa del chatbot (CF-IA-01).
- Definir política de retención de `NotificacionCiudadano` (CF-NOTIF-01).
- Archivar este change cuando el área municipal valide los flujos del portal.
