# Design

## Context

El sistema usa el monolito modular ASP.NET Core MVC/.NET 10 descrito en `openspec/config.yaml`. El módulo `InscripcionDigital` (change `digital-enrollment`) ya provee la sesión ciudadana por DNI + OTP independiente de Identity, los servicios de solicitud y el controlador público. Este change construye sobre esa base sin duplicar ningún componente.

## Goals / Non-Goals

**Goals:**
- Panel principal enriquecido con resumen de trámites, notificaciones recientes y accesos directos.
- Generación automática de notificaciones en cada transición de estado de solicitud.
- Centro de notificaciones con lectura individual y masiva.
- Chatbot flotante disponible en todo el portal, con FAQ y respuestas personalizadas para el ciudadano autenticado.
- API interna protegida por sesión ciudadana para notificaciones y chatbot.

**Non-Goals:**
- Proveedor real de SMS o WhatsApp (el `INotificador` existente permanece simulado).
- Integración con IA externa para el chatbot (primera etapa: motor de palabras clave).
- Modificar las cuentas de personal municipal ni el sistema Identity.
- Crear un segundo padrón de beneficiarios.

## Decisions

### 1. Entidad NotificacionCiudadano separada de Notificacion existente

`Notificacion` (módulo de notificaciones del padrón) gestiona la cola de envío externo para revalidaciones y está acoplada a `RevalidacionBeneficiario`. `NotificacionCiudadano` es una bandeja interna del portal indexada por DNI. Los propósitos son distintos; combinarlas introduciría acoplamiento entre el padrón y el portal.

**Alternativa considerada:** reutilizar `Notificacion`. Se descarta porque su estructura (campos `BeneficiarioActivoId`, `RevalidacionId`) no aplica al portal ciudadano y mezclaría las responsabilidades del módulo de notificaciones del padrón con la bandeja del portal.

### 2. Generación de notificaciones en los servicios de solicitud

Los ganchos de notificación se colocan en `SolicitudInscripcionService` y `SolicitudRevalidacionService`, exactamente donde se ejecutan las transiciones de estado. `NotificacionCiudadanoHelper` agrega la notificación al contexto EF antes del `SaveChangesAsync` del mismo método, por lo que la notificación se persiste atómicamente con el cambio de estado.

**Alternativa considerada:** un background service que observe cambios. Se descarta porque requiere polling o change tracking complejo para un resultado equivalente al gancho directo.

### 3. Índice único filtrado para prevenir duplicados de notificación

```sql
CREATE UNIQUE INDEX UIX_NotifCiudadano_Evento
ON NotificacionesCiudadano (Dni, Tipo, NumeroSeguimiento)
WHERE NumeroSeguimiento IS NOT NULL;
```

Garantiza a nivel de base de datos que el mismo tipo de evento sobre el mismo trámite no genera dos notificaciones, aunque el servicio sea llamado más de una vez.

### 4. API interna del portal con sesión ciudadana

`PortalCiudadanoApiController` verifica la cookie `sesion_ciudadana` en cada endpoint. No usa `[Authorize]` de Identity porque los ciudadanos no tienen `ApplicationUser`. La autorización es por verificación directa del token UUID contra `SesionCiudadana` en base de datos, garantizando que solo el titular del DNI accede a sus datos.

### 5. ChatbotMotor desacoplado

El motor de respuestas está en `ChatbotMotor` (clase estática), separado del controlador. La firma `Responder(string mensaje, ChatbotContexto? ctx)` permite sustituir la implementación interna por una llamada a un proveedor de IA sin cambiar el contrato externo del endpoint `POST /api/portal/chatbot/mensaje`.

**Alternativa considerada:** lógica de respuesta en el controlador. Se descarta porque mezcla presentación y lógica de negocio.

### 6. Chatbot: primera etapa solo lectura

El chatbot consulta datos del ciudadano autenticado mediante los servicios existentes (`ListarPorDniAsync`) en modo solo lectura. Nunca puede cambiar el estado de una solicitud, aprobar, rechazar ni acceder a datos de otro ciudadano.

## Risks / Trade-offs

- **[Proveedor OTP simulado]** El OTP del chatbot no se envía realmente → documentado; en producción se requiere implementar `INotificador` real.
- **[Primera etapa del chatbot]** Respuestas por palabras clave. La cobertura es amplia para el dominio acotado de programas sociales municipales; preguntas muy específicas se redirigen a la municipalidad.
- **[Contención de LocalDB]** Las pruebas de portal con LocalDB pueden sufrir contención al ejecutarse en paralelo → ya documentado en el proyecto; se ejecutan por suites separadas.

## Open Questions

- CF-01: implementar proveedor real de `INotificador` para OTP y notificaciones ciudadanas.
- CF-IA-01: integración con proveedor de IA para el chatbot (segunda etapa).
- CF-NOTIF-01: política de retención y limpieza de notificaciones ciudadanas antiguas.
