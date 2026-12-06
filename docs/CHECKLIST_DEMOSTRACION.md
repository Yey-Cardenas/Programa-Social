# Checklist de Demostración
## Sistema de Gestión de Programas Sociales — Municipalidad Provincial de Huamanga

Marcar cada punto únicamente después de comprobarlo en el entorno de demostración.

---

## INFRAESTRUCTURA

- [x] **Base de datos disponible** — `sqllocaldb info MSSQLLocalDB` muestra estado "En ejecución"
- [x] **Migraciones aplicadas** — 7 migraciones presentes, `ModuloInscripcionDigital` es la última
- [x] **Directorio de documentos** — `C:\ProgramaSocialDocs\` se crea automáticamente al primer uso
- [x] **Compilación limpia** — `dotnet build` termina con 0 errores y 0 advertencias
- [x] **Pruebas aprobadas** — `dotnet test` 76/76 pruebas aprobadas
- [x] **Sin vulnerabilidades** — `dotnet list package --vulnerable --include-transitive` → 0 paquetes vulnerables

---

## ARRANQUE Y ACCESO

- [x] **Aplicación inicia** — `dotnet run` arranca sin excepciones y muestra "Now listening on: http://..."
- [x] **Portal ciudadano disponible** — `http://localhost:5288/Inscripcion` responde con la página de ingreso de DNI
- [x] **Acceso municipal disponible** — `http://localhost:5288/Account/Login` responde con el formulario de login
- [x] **Enlace "Portal ciudadano"** visible en la barra de navegación para cualquier visitante

---

## DATOS DE DEMOSTRACIÓN

- [x] **Seeder ejecutado** — el log de arranque no muestra errores en `DevelopmentDataSeeder` ni `DemoSeeder`
- [x] **Comités creados** — panel municipal → Comités muestra al menos 5 comités activos
- [x] **Beneficiarios en padrón** — Beneficiarios muestra 1000+ registros activos
- [x] **Usuarios municipales** — `personal.prueba` y `dirigente1`..`dirigente5` pueden iniciar sesión
- [x] **Solicitudes de demo** — Bandeja de Solicitudes muestra solicitudes en diferentes estados (Presentada, Observada, Subsanada, Aprobada, Rechazada)
- [x] **Solicitudes de revalidación** — bandeja muestra 2 solicitudes de revalidación (Presentada, Observada)
- [x] **DNI para simular vencimiento** — beneficiaria `90000008` (Noemí Chuchón) existe en el padrón

---

## PORTAL CIUDADANO

- [ ] **Ingreso de DNI** — el campo acepta solo 8 dígitos numéricos; DNI inválido muestra error de validación
- [ ] **OTP en desarrollo** — al ingresar un DNI válido, el código OTP se muestra en un recuadro azul informativo
- [ ] **Verificación OTP** — ingresar el código correcto lleva al menú de trámites
- [ ] **OTP incorrecto** — mensaje de error claro; después de 5 intentos la sesión se bloquea
- [ ] **Menú ciudadano** — muestra botones de Nueva inscripción, Revalidación y Mis solicitudes
- [ ] **Nueva inscripción** — el formulario carga con listas de comités y programas
- [ ] **Presentar inscripción** — devuelve número de seguimiento alfanumérico
- [ ] **Revalidación** — para un beneficiario activo (DNI 90000006), muestra nombre y comité del beneficiario
- [ ] **Mis solicitudes** — muestra solicitudes de todos los estados con motivos de observación visibles
- [ ] **Subsanación accesible** — botón "Subsanar" visible para solicitudes en estado Observada (DNI 90000002)
- [ ] **Formulario de subsanación** — muestra el motivo de observación y permite adjuntar documentos
- [ ] **Seguimiento público** — `/Inscripcion/Seguimiento?numero=XXXXXX` muestra estado sin PII completa

---

## PANEL MUNICIPAL

- [x] **Inicio de sesión** — `personal.prueba` / `Personal123!` inicia sesión correctamente
- [x] **Cambio de contraseña no requerido** — no redirige a cambio obligatorio
- [x] **Bandeja de solicitudes** — pestaña "Solicitudes" visible en la navegación
- [x] **Filtro por tipo** — selector Inscripciones/Revalidaciones/Todos funciona
- [x] **Filtro por estado** — selector Presentada/Observada/etc. filtra correctamente (verificado: Subsanadas=1, Observadas=2)
- [x] **Búsqueda por DNI** — ingresar `90000001` muestra solo esa solicitud
- [x] **Detalle de inscripción** — carga datos, documentos y bitácora (verificado 200 OK)
- [ ] **Detalle de revalidación** — carga datos del beneficiario y documentos
- [x] **Aprobar inscripción subsanada** — aprobar solicitud de DNI `90000003` → "Solicitud aprobada" en bandeja
- [x] **Beneficiario en padrón** — Beneficiarios → buscar DNI `90000004` → aparece como activo (verificado)
- [x] **Observar solicitud** — botón Observar disponible; motivo registrado en bitácora
- [x] **Rechazar solicitud** — botón Rechazar disponible con campo motivo
- [x] **Rechazar solicitud observada** — panel lateral muestra opción de rechazo directo para estado Observada (verificado)
- [ ] **Evaluar documento Aceptar** — badge cambia a verde "Aceptado"
- [ ] **Evaluar documento Rechazar** — badge cambia a rojo "Rechazado"
- [ ] **Descarga de documentos** — botón "Descargar" sirve el archivo correctamente
- [x] **Bitácora visible** — historial de transiciones en el detalle de cada solicitud (verificado)
- [x] **Acceso anónimo bloqueado** — `/Solicitudes` sin sesión redirige a Login (verificado)

---

## REVALIDACIÓN

- [x] **Acceso a /Revalidacion** — pestaña Revalidación visible para personal municipal (verificado 200)
- [x] **Botón Simular vencimiento** — visible SOLO en modo Development para PersonalSubGerencia (verificado)
- [ ] **Simulación funciona** — seleccionar DNI `90000008` y simular vencimiento, confirmar mensaje de éxito
- [ ] **Ciclo aparece en lista** — después de simular, el beneficiario aparece en la lista de pendientes
- [ ] **Solicitud de revalidación presentada** — ciudadano con DNI `90000008` puede presentar revalidación tras simulación
- [ ] **Aprobación de revalidación** — aprobar desde panel municipal → mensaje "Revalidación aprobada en el padrón"
- [ ] **Estado actualizado** — ciclo `RevalidacionBeneficiario.Estado = Completa` (verificar en `/Revalidacion`)

---

## DOCUMENTOS Y ALMACENAMIENTO PRIVADO

- [ ] **Subida de PDF válido** — aceptado correctamente
- [ ] **Subida de JPEG/PNG válido** — aceptado correctamente
- [ ] **Archivo con extensión falsa** — EXE disfrazado de PDF es rechazado con mensaje de error
- [ ] **Archivo mayor al límite** — rechazado con mensaje claro (límite: 5 MB)
- [ ] **Almacenamiento fuera de wwwroot** — los archivos se guardan en `C:\ProgramaSocialDocs\`, no en `wwwroot`
- [ ] **Nombres UUID en disco** — los nombres de archivo en disco no revelan el nombre original
- [ ] **Descarga requiere sesión municipal** — acceso anónimo a `/Solicitudes/DescargarDocumento/1` redirige a Login
- [ ] **Descarga requiere sesión ciudadana** — acceso sin cookie de sesión a `/Inscripcion/DescargarDocumentoCiudadano/1` redirige al portal

---

## REPORTES Y MÓDULOS EXISTENTES

- [ ] **Cobertura accesible** — `/Reportes/Cobertura` carga con datos por comité
- [ ] **Exportar CSV** — genera y descarga el archivo correctamente
- [ ] **Importar histórico** — `/Importar` carga la interfaz de importación CSV
- [ ] **Alertas de duplicados** — `/Alertas` carga la lista de alertas para PersonalSubGerencia
- [ ] **Notificaciones** — `/Notificaciones` carga la lista de notificaciones de revalidación

---

## SEGURIDAD

- [x] **OTP no visible en producción** — `IsDevelopment()` protege el bloque `TempData["OtpDevMode"]` (verificado en código)
- [x] **Clave HMAC** — `appsettings.json` contiene placeholder; no hay secretos reales en el repositorio
- [x] **CSRF** — todos los formularios POST tienen token antiforgery (verificado en código)
- [x] **Sin vulnerabilidades NuGet** — `dotnet list package --vulnerable --include-transitive` → 0 paquetes vulnerables
- [x] **Acceso cruzado bloqueado** — ciudadano con DNI A no puede ver solicitudes de ciudadano con DNI B (prueba xUnit aprobada)

---

## ESTADO FINAL PREVIO A LA DEMOSTRACIÓN

Completar solo cuando todos los puntos anteriores estén verificados:

- [ ] Todos los puntos de infraestructura: ✓
- [ ] Todos los puntos de portal ciudadano: ✓
- [ ] Todos los puntos del panel municipal: ✓
- [ ] Revalidación funcional: ✓
- [ ] Documentos y almacenamiento: ✓
- [ ] Seguridad revisada: ✓
- [ ] Pruebas automatizadas: ✓

**Sistema listo para demostración:** ☐

---

## Comandos de verificación rápida

```powershell
# Estado del sistema
sqllocaldb info MSSQLLocalDB

# Compilación
dotnet build "c:\Programa Social\Proyecto.slnx" --no-restore

# Pruebas rápidas (sin DomainServices que son lentas)
dotnet test "c:\Programa Social\Proyecto.Tests\Proyecto.Tests.csproj" --no-build `
  --filter "DisplayName~Seguridad|DisplayName~InscripcionDigital|DisplayName~AccountController|DisplayName~HomeController"

# Vulnerabilidades
dotnet list "c:\Programa Social\Proyecto.slnx" package --vulnerable --include-transitive

# Iniciar aplicación
dotnet run --project "c:\Programa Social\Proyecto\Proyecto.csproj"
```
