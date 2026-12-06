# Design

## Context

El proyecto es un monolito modular ASP.NET Core MVC sobre .NET 10 con EF Core, SQL Server, ASP.NET Core Identity e `IMemoryCache`. Todos los cambios respetan el flujo Controlador → Servicio → Unidad de Trabajo/Repositorio → EF Core documentado en `arquitectura/enfoque-arquitectonico.md` y `openspec/config.yaml`.

El módulo `digital-enrollment` agrega un canal de acceso ciudadano sin romper los módulos existentes. Los servicios `BeneficiarioService`, `RevalidacionService`, `DuplicateDetectionService`, `NotificacionesService` y `AuditoriaService` se reutilizan sin modificación.

Los detalles de cada decisión a continuación corresponden a las decisiones aprobadas durante las fases de diagnóstico (Fase 1) y refinamiento (Fase 1.2).

## Goals / Non-Goals

**Goals:**
- Proporcionar un canal digital para que los ciudadanos presenten solicitudes de inscripción y de revalidación.
- Mantener al personal municipal como único actor que puede modificar el padrón o aprobar revalidaciones.
- Garantizar que el portal no expone información personal de terceros.
- Proteger los documentos adjuntos de acceso no autorizado.
- Reutilizar la infraestructura existente de identidad, auditoría y notificaciones.

**Non-Goals:**
- Crear un segundo padrón de beneficiarios.
- Otorgar acceso Identity a ciudadanos.
- Permitir que el ciudadano modifique directamente el padrón.
- Integrar con RENIEC o SISFOH.
- Implementar un proveedor real de SMS o WhatsApp (se reutiliza `INotificador`/`NotificadorSimulado`).

## Decisions

### 1. Sesión ciudadana independiente de ASP.NET Core Identity

El ciudadano no obtiene un `ApplicationUser`. Se gestiona mediante una entidad `SesionCiudadana` propia que almacena un token UUID (cookie HttpOnly), el hash HMACSHA256 del OTP, la fecha de expiración, el contador de intentos fallidos y la dirección IP de origen.

**Rationale:** `ApplicationUser` está acoplado a los roles municipales, al `ComiteId` y al filtro `AccountStateFilter`. Extenderlo para ciudadanos mezclaría dos actores con ciclos de vida radicalmente distintos y expondría al ciudadano a lógica de negocio municipal incorrecta.

**Alternativa considerada:** crear un rol ciudadano en Identity. Se descarta porque contamina el sistema de gestión de personal con miles de registros sin funcionalidad operativa y abre vectores de escalada de privilegios.

### 2. OTP con HMACSHA256, control de intentos en base de datos

El código OTP se genera en memoria, se envía al ciudadano mediante `INotificador` y se almacena únicamente su hash HMACSHA256 en `SesionCiudadana.OtpHash`. La clave secreta HMAC se lee de la configuración de la aplicación (`Otp:ClaveSecreta`) y nunca se persiste en base de datos ni en el repositorio.

Parámetros configurables:
- `Otp:VidaMinutos` (default 10): tiempo de vida del código.
- `Otp:MaxIntentosFallidos` (default 5): intentos antes de invalidar la sesión.
- `Otp:LongitudCodigo` (default 6): cantidad de dígitos.
- `Sesion:VidaMinutos` (default 30): vida de la cookie de sesión tras verificación.

Cada intento fallido incrementa `SesionCiudadana.IntentosFallidos`. Al alcanzar el máximo, `Invalidada` se pone en `true` y el ciudadano debe reiniciar desde el ingreso de DNI. El OTP es de un solo uso: se invalida tras la primera verificación correcta.

**Rationale:** almacenar el hash impide que un atacante con acceso de lectura a la base de datos reutilice códigos. Controlar intentos en base de datos garantiza que el límite sobrevive reinicios de servidor.

**Alternativa considerada:** OTP sin persistencia (solo en caché). Se descarta porque una caché local al proceso no garantiza el control de intentos ante múltiples instancias o reinicios.

### 3. Respuesta uniforme al ingresar DNI (anti-enumeración)

El endpoint de ingreso de DNI devuelve siempre la misma respuesta, independientemente de si el DNI existe en el padrón o si tiene teléfono registrado. Esto impide usar el portal como oráculo para identificar beneficiarios activos por DNI.

**Rationale:** un portal público que diferenciara respuestas permitiría confirmar la inscripción de cualquier persona conociendo solo su DNI.

### 4. Dos FK opcionales en DocumentoAdjunto con restricción CHECK

La tabla `DocumentosAdjuntos` incluye dos columnas FK opcionales: `SolicitudInscripcionId` y `SolicitudRevalidacionId`. Una restricción CHECK a nivel de base de datos garantiza que exactamente una de las dos tenga valor:

```sql
CONSTRAINT CK_DocumentoAdjunto_UnaFK
    CHECK (
        (SolicitudInscripcionId IS NOT NULL AND SolicitudRevalidacionId IS NULL) OR
        (SolicitudInscripcionId IS NULL AND SolicitudRevalidacionId IS NOT NULL)
    )
```

Esto permite integridad referencial real, que no es posible con el patrón polimórfico de tipo+id genérico.

**Alternativa considerada:** tabla polimórfica con columna `TipoSolicitud` y FK genérica. Se descarta porque SQL Server no puede imponer integridad referencial en una FK polimórfica.

### 5. Índice único filtrado por estados activos para prevenir solicitudes duplicadas

Se define como "solicitud activa" aquella cuyo estado es `Presentada` (0), `Observada` (1) o `EnSubsanacion` (4).

Para inscripciones:
```sql
CREATE UNIQUE INDEX UIX_SolicitudInscripcion_DniActiva
    ON SolicitudesInscripcion (Dni)
    WHERE Estado IN (0, 1, 4)
```

Para revalidaciones:
```sql
CREATE UNIQUE INDEX UIX_SolicitudRevalidacion_BeneficiarioActivo
    ON SolicitudesRevalidacion (BeneficiarioId)
    WHERE Estado IN (0, 1, 4)
```

Los servicios validan la existencia de solicitud activa dentro de una transacción serializable antes de insertar, del mismo modo que `BeneficiarioService.RegistrarAsync` valida DNI duplicados. El índice es el mecanismo de protección definitivo ante condiciones de carrera.

**Alternativa considerada:** solo validación a nivel de servicio. Se descarta porque no protege ante solicitudes concurrentes que superen la comprobación antes de confirmar.

### 6. SolicitudRevalidacion almacena BeneficiarioId, no RevalidacionId

`RevalidacionService.RevalidarAsync` recibe `beneficiarioId` como parámetro de identificación. La entidad `RevalidacionBeneficiario` puede no existir en el momento en que el ciudadano presenta la solicitud, ya que `CalcularPendientesAsync` crea esas filas de forma perezosa al consultarlas.

Almacenar `RevalidacionBeneficiario.Id` en la solicitud crearía un acoplamiento frágil a un registro que puede no existir todavía. El vínculo correcto es `BeneficiarioId`.

**Alternativa considerada:** almacenar `RevalidacionId`. Se descarta porque el id del ciclo puede no existir al momento de la presentación ciudadana.

### 7. La aprobación siempre pasa por los servicios existentes del padrón

Al aprobar una solicitud de inscripción, `SolicitudInscripcionService.AprobarAsync` llama a `BeneficiarioService.RegistrarAsync`. Esta función aplica la validación de DNI duplicado con transacción serializable, registra el `HistorialCambio` y maneja la alerta de duplicado si corresponde.

Al aprobar una solicitud de revalidación, `SolicitudRevalidacionService.AprobarAsync` llama a `RevalidacionService.RevalidarAsync`. Esta función verifica las precondiciones del ciclo, marca la `RevalidacionBeneficiario` como `Completa` y gestiona las notificaciones activas.

Ningún controlador ni servicio del módulo `digital-enrollment` escribe directamente en `Beneficiarios` ni en `Revalidaciones`.

**Rationale:** mantiene las invariantes del padrón y la trazabilidad del historial de cambios bajo las mismas reglas que el flujo interno.

### 8. Bitácora independiente de HistorialCambio

`HistorialCambio` registra el ciclo de vida del padrón: altas, modificaciones e inactivaciones de beneficiarios. La tabla `BitacoraInscripcionDigital` registra el ciclo de vida del proceso de solicitudes: cambios de estado, actor, tipo de actor y justificación.

Los dos registros coexisten y tienen propósitos distintos. La creación del `HistorialCambio` ocurre dentro de `BeneficiarioService.RegistrarAsync` al aprobar; no se duplica manualmente en el módulo de inscripción.

### 9. Almacenamiento de documentos fuera de wwwroot con UUID en disco

La ruta base de almacenamiento se configura en `Documentos:RutaBase`. El nombre del archivo en disco es un UUID generado por el sistema. El nombre original se conserva en `DocumentosAdjuntos.NombreOriginal`. La descarga siempre pasa por un endpoint autenticado que verifica que el solicitante tiene acceso a esa solicitud específica.

```
{RutaBase}/
  inscripciones/{solicitudId}/{uuid}.bin
  revalidaciones/{solicitudId}/{uuid}.bin
```

### 10. Validación de archivos por magic numbers

El servicio `DocumentoService` lee los primeros bytes del stream de cada archivo y los compara contra la tabla de magic numbers permitidos antes de guardar en disco:

| Tipo | Magic numbers |
|---|---|
| PDF | `25 50 44 46` (`%PDF`) |
| JPEG | `FF D8 FF` |
| PNG | `89 50 4E 47` |

Se rechaza cualquier archivo cuyo encabezado no coincida con un tipo permitido, independientemente de la extensión declarada.

Parámetros configurables:
- `Documentos:RutaBase`: directorio físico de almacenamiento.
- `Documentos:TamanioMaximoMb` (default 5): tamaño máximo por archivo.
- `Documentos:MaxPorSolicitud` (default 5): documentos máximos por solicitud.

### 11. EstadoSolicitud con 6 estados y EstadoDocumento con 4 estados

```
EstadoSolicitud:
  Presentada    = 0  — estado inicial al presentar el ciudadano
  Observada     = 1  — personal detecta deficiencias; solicita subsanación
  Aprobada      = 2  — estado terminal positivo
  Rechazada     = 3  — estado terminal negativo
  EnSubsanacion = 4  — ciudadano abrió la solicitud para subsanar
  Subsanada     = 5  — ciudadano completó la subsanación; pendiente de nueva revisión

EstadoDocumento:
  Cargado      = 0  — recién subido, sin revisión
  Aceptado     = 1  — personal lo marcó como válido
  Rechazado    = 2  — personal lo marcó como inválido; requiere reemplazo
  Reemplazado  = 3  — ciudadano subió una nueva versión; estado terminal del documento original
```

## Risks / Trade-offs

- **[OTP sin proveedor real]** `INotificador` está registrado como `NotificadorSimulado`. El flujo OTP funciona sin envío real; el ciudadano no recibe el código. Para producción se deberá registrar una implementación real de `INotificador`. Se documenta como limitación, no como bloqueante.
- **[ComiteId nullable en SolicitudInscripcion]** Si el ciudadano no conoce su comité, el campo queda nulo y el personal debe asignarlo al aprobar. Esto requiere confirmación funcional: la especificación documenta ambos casos posibles.
- **[Retención de documentos]** La política de retención de documentos de solicitudes resueltas no está definida por el área municipal. Los documentos se conservan indefinidamente hasta que se defina y configure una política explícita.
- **[Clave secreta HMAC]** La clave `Otp:ClaveSecreta` debe gestionarse como secreto de producción (variable de entorno o almacén de secretos). No debe persistirse en `appsettings.json` ni en el repositorio.

## Migration Plan

1. Crear las entidades del módulo `InscripcionDigital` en `Proyecto/Modules/InscripcionDigital/`.
2. Registrar las nuevas entidades en `AppDbContext` con sus configuraciones Fluent API, índices filtrados y restricción CHECK.
3. Generar la migración EF Core con nombre `ModuloInscripcionDigital`.
4. Revisar los índices y la restricción CHECK antes de aplicar.
5. Implementar los servicios `SesionCiudadanaService`, `OtpService`, `DocumentoService`, `SolicitudInscripcionService` y `SolicitudRevalidacionService` con sus interfaces.
6. Implementar los controladores `InscripcionController` y `SolicitudesController`.
7. Implementar las vistas Razor en `Views/Inscripcion/` y `Views/Solicitudes/`.
8. Actualizar `Program.cs` y `appsettings.json`.
9. Implementar las pruebas xUnit.
10. Ejecutar `dotnet build` y `dotnet test`.

## Open Questions

Las siguientes decisiones requieren confirmación funcional del área municipal antes de implementar. No bloquean la especificación pero sí condicionan detalles de implementación:

- **CF-01** ¿El OTP es obligatorio para presentar solicitud? ¿Se acepta una solicitud con `OtpVerificado = false`?
- **CF-02** ¿Se acepta solicitud de revalidación antes de que venza el período de revalidación del beneficiario?
- **CF-03** ¿Qué campos puede proponer actualizar el ciudadano en la solicitud de revalidación?
- **CF-04** ¿Es obligatorio que el ciudadano seleccione un comité en la inscripción?
- **CF-05** ¿Qué tipos de documentos son requeridos mínimamente?
- **CF-06** ¿Cuántos días/meses después de resolver una solicitud se pueden eliminar sus documentos?
- **CF-07** ¿Pueden los dirigentes de comité ver solicitudes de su comité antes de que se aprueben?
