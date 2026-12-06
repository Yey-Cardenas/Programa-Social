# Tasks

## 1. Entidades y persistencia

- [x] 1.1 (InscripcionDigital, RF-15/RF-16) Crear entidades `SolicitudInscripcion`, `SolicitudRevalidacion`, `DocumentoAdjunto`, `SesionCiudadana`, `BitacoraInscripcionDigital` y enums `EstadoSolicitud` (6 estados) / `EstadoDocumento` (4 estados); verificado compilación limpia.
- [x] 1.2 (InscripcionDigital, RF-15/RF-16) Registrar entidades en `AppDbContext` con Fluent API, índices únicos filtrados por estados activos y restricción CHECK `CK_DocumentoAdjunto_UnaFK`; migración `20261203210315_ModuloInscripcionDigital` generada y aplicada en desarrollo.

## 2. Servicios del módulo

- [x] 2.1 (InscripcionDigital) `SesionCiudadanaService`: creación de sesión con token UUID, hash HMACSHA256 del OTP, verificación con control de intentos en DB, OTP de un solo uso, limpieza periódica. Verificado con 3 pruebas xUnit.
- [x] 2.2 (InscripcionDigital, RF-15) `SolicitudInscripcionService`: presentar (transacción serializable, índice único filtrado), aprobar (delega en `BeneficiarioService.RegistrarAsync`), observar, rechazar, iniciar/completar subsanación (autorizado por DNI). Verificado con 7 pruebas xUnit.
- [x] 2.3 (InscripcionDigital, RF-16) `SolicitudRevalidacionService`: presentar (vincula `BeneficiarioId`), aprobar (delega en `RevalidacionService.RevalidarAsync`), observar, rechazar, subsanar. Verificado con 3 pruebas xUnit.
- [x] 2.4 (InscripcionDigital) `DocumentoService`: validación por magic numbers (PDF/JPEG/PNG), almacenamiento UUID fuera de `wwwroot`, reemplazo de documentos rechazados, cambio de estado (Cargado→Aceptado/Rechazado), descarga por stream. Verificado con 3 pruebas xUnit + smoke test HTTP.

## 3. Controladores

- [x] 3.1 (InscripcionDigital) `InscripcionController` (público): DNI → OTP → menú → nueva inscripción → revalidación → mis solicitudes → subsanar inscripción/revalidación → seguimiento → descarga de documento ciudadano. Verificado end-to-end HTTP.
- [x] 3.2 (InscripcionDigital) `SolicitudesController` (roles municipales): bandeja con filtros por tipo/estado/DNI, detalle inscripción, detalle revalidación, aprobar/observar/rechazar inscripción y revalidación, aceptar/rechazar documento, descarga de documento con verificación de alcance. Verificado end-to-end HTTP.

## 4. Vistas Razor

- [x] 4.1 (InscripcionDigital) Vistas públicas `Views/Inscripcion/`: `Index`, `VerificarOtp`, `Menu`, `NuevaInscripcion`, `Revalidacion`, `Seguimiento` (con TempData de subsanación completada y link a MisSolicitudes), `ConsultarSeguimiento`, `MisSolicitudes`, `Subsanar`.
- [x] 4.2 (InscripcionDigital) Vistas municipales `Views/Solicitudes/`: `Index` (con contador de solicitudes), `DetalleInscripcion` (panel Rechazar visible para estado Observada), `DetalleRevalidacion` (ídem).

## 5. Integración y navegación

- [x] 5.1 (InscripcionDigital) Servicios registrados en `Program.cs`; configuración `Otp`, `Sesion`, `Documentos` en `appsettings.json` y `appsettings.Development.json`.
- [x] 5.2 (InscripcionDigital) Enlace "Portal ciudadano" en barra de navegación principal; pestaña "Solicitudes" para personal municipal en la navegación de pestañas del `_Layout.cshtml`. Enlace "Mis solicitudes" visible en menú principal del ciudadano.

## 6. Pruebas y validación

- [x] 6.1 (InscripcionDigital) `dotnet restore` y `dotnet build`: 0 errores, 0 advertencias.
- [x] 6.2 (InscripcionDigital) `dotnet test`: **70/70 pruebas superadas** (Fase 2). Fase 3 agrega 4 nuevas pruebas de seguridad.
- [x] 6.3 (InscripcionDigital) Flujo end-to-end HTTP verificado: inscripción → observación municipal → subsanación ciudadana (nueva sesión) → aprobación → padrón actualizado.

---

## FASE 3 — Auditoría, corrección y optimización

### 7. Seguridad

- [x] 7.1 (Seguridad) OTP en producción: `TempData["OtpDevMode"]` ahora se asigna **solo cuando `env.IsDevelopment()`**. `IWebHostEnvironment` inyectado en `InscripcionController`. En producción el bloque no se ejecuta. Archivo: `Proyecto/Controllers/InscripcionController.cs`.
- [x] 7.2 (Seguridad) CSRF: todos los formularios POST de `InscripcionController` y `SolicitudesController` tienen `[ValidateAntiForgeryToken]`. Verificado en lectura de código.
- [x] 7.3 (Seguridad) IDOR en documentos: `DescargarDocumentoCiudadano` verifica DNI de sesión; `SolicitudesController.DescargarDocumento` verifica alcance de comité. Ambos verificados, sin cambios necesarios. Mejorado caso `else` para doc sin FK — devuelve `NotFound`.
- [x] 7.4 (Seguridad) Anti-enumeración de DNI: respuesta uniforme en `IngresarDni`. No hay `LogWarning` que revele si el DNI existe. Verificado.
- [x] 7.5 (Seguridad) `SesionCiudadanaToken` documentado en `SolicitudInscripcion` y `SolicitudRevalidacion` como campo de trazabilidad sin uso activo para autorización. No se genera migración todavía.
- [x] 7.6 (Seguridad) `ClaveSecreta` HMAC: `appsettings.json` tiene placeholder correcto. `SesionCiudadanaService` la consume via `configuration["Otp:ClaveSecreta"]`. `appsettings.Development.json` no la sobreescribe — usa el mismo placeholder, correcto.
- [x] 7.7 (Seguridad) Validación de tamaño en controller: `NuevaInscripcion` y `Revalidacion` (POST) ahora validan que ningún archivo supere 5 MB antes de llamar al service, mejorando UX con mensaje de error explícito.

### 8. Rendimiento

- [x] 8.1 (Rendimiento) `SesionCiudadanaService.LimpiarSesionesExpiradasAsync` cambiado de `ToListAsync` + `RemoveRange` a `ExecuteDeleteAsync` para evitar cargar todas las filas en memoria. Archivo: `Modules/InscripcionDigital/Services/SesionCiudadanaService.cs`.
- [x] 8.2 (Rendimiento) `DocumentoService.RutaBase`: fallback explícito cuando la configuración está vacía. Documentado con comentario. Archivo: `Modules/InscripcionDigital/Services/DocumentoService.cs`.
- [x] 8.3 (Rendimiento) Consultas N+1: `ListarActivasAsync` usa `Include` con `AsNoTracking`. `SolicitudesController.Index` no hace cargas adicionales. Verificado.

### 9. Lógica de negocio

- [x] 9.1 (Negocio) `ListarPorDniAsync` (inscripción y revalidación) devuelve todos los estados sin filtro. Verificado — `MisSolicitudes` muestra historial completo.
- [x] 9.2 (Negocio) `PresentarAsync` inscripción registra bitácora con `TipoActorBitacora.Ciudadano`. La prueba `Subsanacion_FlujoCompleto_ObservadaASubsanada` espera 3 entradas ciudadano: (1) Presentada, (2) EnSubsanacion, (3) Subsanada. Verificado correcto.
- [x] 9.3 (Negocio) CF-02 documentado en `SolicitudRevalidacionService.PresentarAsync`: el sistema verifica beneficiario activo pero no bloquea si ya tiene revalidación vigente anterior — el comité evalúa en contexto.
- [x] 9.4 (Negocio) `AprobarAsync` inscripción: mensaje claro cuando `ComiteId` es null ("La solicitud no tiene comité asignado. Obsérvela para asignarlo."). Verificado.
- [x] 9.5 (Negocio) `AprobarAsync` inscripción con DNI ya activo: registra transición a `Observada` con motivo técnico en bitácora. Verificado en código.

### 10. UX/UI

- [x] 10.1 (UX) `Seguimiento.cshtml`: TempData "Subsanación completada" se muestra. Redirección tras subsanación lleva al seguimiento con `TempData["Mensaje"]` correcto. Verificado.
- [x] 10.2 (UX) `Menu.cshtml`: enlace a `MisSolicitudes` ya estaba presente y visible. Verificado.
- [x] 10.3 (UX) `DetalleInscripcion.cshtml` y `DetalleRevalidacion.cshtml`: estado `Observada` ahora muestra panel de **Rechazar** (sin Aprobar/Observar). Implementado con variable `estaObservada`.
- [x] 10.4 (UX) `Seguimiento.cshtml`: alerta en estado Observada tiene link correcto a `MisSolicitudes` via `asp-action`. Verificado.

### 11. Integración con módulos existentes

- [x] 11.1 (Integración) `InscripcionDigital` NO llama a `NotificacionesService` directamente. Documentado en `SolicitudInscripcionService`. Verificado.
- [x] 11.2 (Integración) `InscripcionDigital` NO llama a `IAuditoriaService`. Solo `BeneficiarioService` lo invoca al crear el beneficiario en `AprobarAsync`. Verificado — ningún servicio del módulo importa ni usa `IAuditoriaService`.
- [x] 11.3 (Integración) `SolicitudesController.AprobarRevalidacion` pasa `comiteId: null` a `RevalidarAsync`. Correcto: el comité del beneficiario ya está en DB; `DirigenteComite` está restringido por `PuedeVerRevalidacion` antes de llegar a la aprobación.

### 12. Pruebas nuevas (Fase 3)

- [x] 12.1 Archivo `Proyecto.Tests/InscripcionDigitalSeguridadTests.cs` creado con 4 pruebas:
  - `Subsanacion_ConDniIncorrecto_Rechaza` (Tarea 7D)
  - `Documento_PngValido_MagicNumber_SeAcepta` (Tarea 7E)
  - `Documento_PngConCabeceraExe_Rechaza` (Tarea 7E complementaria)
  - `Documento_SuperaLimiteMaxPorSolicitud_Rechaza` (Tarea 7F)
  - `Documento_ReemplazarNoContaContraLimite` (Tarea 7F complementaria)
- [x] 12.2 Documentado (Tarea 7G): `SolicitudInscripcionService.PresentarAsync` acepta solicitudes sin verificar sesión activa — la verificación está en el controller (`ObtenerSesionActivaAsync`). Diseño intencional para separación de responsabilidades.

### 13. Base de datos

- [x] 13.1 Migración `ModuloInscripcionDigital` confirmada como la última. Verificado con `dotnet ef migrations list`.
- [x] 13.2 Entidades en snapshot: `SesionCiudadana`, `SolicitudInscripcion`, `SolicitudRevalidacion`, `DocumentoAdjunto`, `BitacoraInscripcionDigital` presentes.
- [x] 13.3 `BitacoraHelper.Registrar` no llama a `SaveChangesAsync` — el caller lo hace. Verificado en código.

### 14. Producción

- [x] 14.1 `appsettings.json`: `ClaveSecreta` tiene placeholder correcto. `appsettings.Development.json` no la sobreescribe.
- [x] 14.2 `Documentos:RutaBase`: fallback explícito a `Path.GetTempPath()` cuando vacío. Documentado.
- [x] 14.3 Cookies: `Secure = Request.IsHttps` correcto para desarrollo HTTP. Documentado que producción debe forzar HTTPS.
- [x] 14.4 Paquetes vulnerables: **0 vulnerabilidades** confirmadas con `dotnet list package --vulnerable`.

## Workflow follow-up

- Migración `20261203210315_ModuloInscripcionDigital` ya aplicada en desarrollo. Ejecutar `dotnet ef database update` en producción.
- **Producción OTP**: registrar implementación real de `INotificador` (SMS/WhatsApp). El bloque `TempData["OtpDevMode"]` ya solo corre en `IsDevelopment()`.
- **Producción HTTPS**: configurar `Secure = true` forzado en cookies (no condicional a `Request.IsHttps`) o usar middleware HTTPS redirection.
- **Producción ClaveSecreta**: mover `Otp:ClaveSecreta` a variable de entorno o Azure Key Vault antes del despliegue.
- **SesionCiudadanaToken**: eliminar campo en migración futura cuando el área confirme que no se necesita para auditorías históricas (CF-07).
- Revisar preguntas CF-01 a CF-07 de `design.md` con el área municipal.
