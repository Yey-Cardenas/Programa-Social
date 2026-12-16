# Matriz de trazabilidad

Estados permitidos: Implementado, Parcialmente implementado, No implementado y No verificable.

| Código | Requerimiento | Módulo | Funcionalidad implementada | Archivos principales | Evidencia técnica | Estado |
|---|---|---|---|---|---|---|
| RF-01 | Gestionar beneficiarios | Beneficiarios | CRUD, activación e inactivación | `BeneficiariosController.cs`, `BeneficiarioService.cs` | Entidad, servicio y vistas | Implementado |
| RF-02 | Detectar duplicados por DNI | Duplicados | Consulta de coincidencias y alertas | `DuplicateDetectionService.cs`, `AlertasController.cs` | Índice activo por DNI y alertas | Implementado |
| RF-03 | Actualizar beneficiarios | Beneficiarios | Edición e historial | `BeneficiariosController.cs`, `HistorialCambio.cs` | Operaciones de auditoría | Implementado |
| RF-04 | Desactivar beneficiarios | Beneficiarios | Cambio de estado activo | `BeneficiariosController.cs`, `BeneficiarioService.cs` | Filtro por activo | Implementado |
| RF-05 | Resolver alertas | Duplicados | Bandeja y resolución | `AlertasController.cs`, `AlertasDuplicadosService.cs` | Estado y responsable de alerta | Implementado |
| RF-06 | Revalidar beneficiariamente | Revalidación | Ciclo automático y manual | `RevalidacionService.cs`, `RevalidacionBackgroundService.cs` | Host y entidades | Implementado |
| RF-07 | Notificaciones | Notificaciones | Cola, simulador y estado | `NotificacionService.cs`, `NotificadorSimulado.cs` | Entidades y vistas | Parcialmente implementado |
| RF-08 | Cobertura geográfica | Reportes | Reportes agregados por alcance | `ReportesService.cs`, `Cobertura.cshtml` | Caché y vista de cobertura | Parcialmente implementado |
| RF-09 | Reportes/exportación | Reportes | Generación y exportación CSV | `ReportesController.cs`, `ReportesService.cs` | Endpoint y modelos | Parcialmente implementado |
| RF-10 | Importación histórica | Staging | Carga CSV, validación, aprobación | `StagingService.cs`, `ImportacionCsvParser.cs` | Lotes y filas staging | Implementado |
| RF-11 | Roles y permisos | Autenticación | Identity, roles y comités | `AccountController.cs`, `RoleSeeder.cs` | Policy y filtro de cuenta | Implementado |
| RF-12 | Inscripción ciudadana | Inscripción digital | Solicitud, OTP y seguimiento | `InscripcionController.cs`, solicitudes | Servicios y vistas | Implementado |
| RF-13 | Revalidación ciudadana | Inscripción digital | Solicitud y revisión | `SolicitudRevalidacionService.cs`, `SolicitudesController.cs` | Entidad y flujo | Implementado |
| RF-14 | Subsanación | Inscripción digital | Observación y nueva carga | `InscripcionController.cs`, modelos | Pruebas de subsanación | Implementado |
| RF-15 | PWA offline | Offline | Registro y sincronización local | `OfflineController.cs`, `wwwroot` | Service worker y entidad local | Implementado |
| RNF-01 | Arquitectura modular | General | Monolito modular por módulos | `Proyecto/Modules` | Organización y DI | Implementado |
| RNF-02 | Base SQL Server | Datos | EF Core y migraciones | `AppDbContext.cs`, `/Migrations` | ORM y esquema | Implementado |
| RNF-03 | Autorización por datos | API/API MVC | Filtro por comité | `ComiteAccessHandler.cs`, claims | Pruebas unitarias | Implementado |
| RNF-04 | Seguridad OTP | Ciudadano | OTP HMAC y clave secreta | `SesionCiudadanaService.cs`, `Program.cs` | Pruebas de seguridad | Parcialmente implementado |
| RNF-05 | Rendimiento API | API | Paginación y proyección | `BeneficiariosApiController.cs` | Pruebas unitarias SQL | Parcialmente implementado |
| RNF-06 | Disponibilidad Azure | Azure | Configuración anticipada | `Program.cs` | No existe evidencia Azure | No verificable |
| RNF-07 | Copias de seguridad | Operación | No implementada en el repositorio | — | Sin política o servicio encontrado | No verificable |
| RNF-08 | Monitorización | Operación | No implementada en el repositorio | — | Sin configuración Application Insights | No implementado |
