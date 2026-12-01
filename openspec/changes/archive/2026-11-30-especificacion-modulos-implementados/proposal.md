# Proposal

## Why

Las especificaciones actuales mezclan objetivos de análisis con comportamiento presente en el repositorio. Este cambio establece contratos verificables a partir del código y de las pruebas xUnit, y hace visibles las brechas sin atribuir al sistema capacidades que todavía no tiene.

## What Changes

- Actualizar las capacidades existentes con escenarios respaldados por la implementación, incluyendo sus límites y errores observables.
- Documentar capacidades implementadas que todavía no tienen una especificación propia.
- Incluir una sección **No implementado** para cada capacidad con brechas pertinentes, como integraciones externas, exportaciones no disponibles, umbrales no comprobados o pruebas de navegador pendientes.
- Relacionar requisitos, archivos, pruebas xUnit y capturas existentes en `docs/sdd/trazabilidad.md`; indicar `pendiente` cuando falte evidencia.
- Registrar en `design.md`, `tasks.md` y `docs/sdd/solid-y-patrones.md` únicamente decisiones, patrones y trabajo que puedan comprobarse en el repositorio.
- No modificar código, pruebas ni `DevelopmentDataSeeder`; no reescribir cambios OpenSpec archivados.

## Capabilities

### New Capabilities
- `committee-management`: creación, consulta, edición y desactivación de comités.
- `leader-accounts`: creación, asociación a comité, contraseña temporal, cambio obligatorio y administración de cuentas de dirigentes.
- `authentication`: inicio y cierre de sesión, mensajes de resultado, bloqueo y cambio de contraseña.
- `beneficiary-api`: operaciones REST de beneficiarios, autorización y respuestas HTTP observables.
- `public-home`: página inicial pública sin cifras personales.

### Modified Capabilities
- `beneficiary-management`: registro, edición, inactivación, auditoría y validación de beneficiarios.
- `duplicate-detection`: detección de DNI activo, caché y gestión de alertas.
- `role-based-access`: alcance por comité y restricciones por rol.
- `periodic-revalidation`: programación, revisión, periodo de gracia y procesamiento.
- `beneficiary-notifications`: cola, límites, reintentos y estado real del notificador.
- `coverage-reporting`: agregados por comité/programa y exportación CSV.
- `historical-data-staging`: validación, revisión, aprobación y descarte de lotes CSV.
- `offline-beneficiary-registration`: almacenamiento local, sincronización e idempotencia observables.

## Impact

Solo se modificarán artefactos documentales bajo `openspec/changes/especificacion-modulos-implementados/` y los documentos solicitados bajo `docs/sdd/`. No se cambiarán archivos de ejecución, pruebas, datos de desarrollo ni cambios archivados. Las capacidades se describirán según la aplicación ASP.NET Core MVC/.NET 10, EF Core 10 y SQL Server configurada en el proyecto; las integraciones y mediciones que no estén implementadas o probadas quedarán identificadas como pendientes.
