# Proposal

## Why

El sistema actual gestiona el padrón de beneficiarios mediante procesos iniciados por personal municipal y dirigentes de comité. Los ciudadanos no tienen ningún canal digital para presentar una solicitud de inscripción como nuevos beneficiarios ni para declarar disponibilidad para la revalidación periódica. Esto obliga al personal a gestionar presencialmente el volumen completo de trámites y a los ciudadanos a asistir físicamente a las oficinas municipales.

Este cambio incorpora un portal web ciudadano que permite presentar solicitudes de inscripción y revalidación de forma digital. El portal no otorga al ciudadano acceso directo al padrón ni a los ciclos de revalidación. Toda modificación del padrón y toda aprobación de revalidación continúan siendo responsabilidad exclusiva del personal municipal, que emplea los servicios existentes ya especificados y verificados.

## What Changes

- Incorpora un canal de acceso ciudadano por DNI con verificación OTP, independiente de ASP.NET Core Identity.
- Introduce la capacidad `digital-enrollment` para la presentación, gestión documental, seguimiento y resolución de solicitudes de inscripción y de revalidación.
- Integra el flujo de aprobación con `BeneficiarioService.RegistrarAsync` para las inscripciones y con `RevalidacionService.RevalidarAsync` para las revalidaciones, sin crear rutas de escritura directas al padrón desde el portal.
- Añade una bitácora propia del proceso de solicitudes, independiente de `HistorialCambio` que registra el padrón.
- Extiende la interfaz web con nuevas vistas Razor y Bootstrap para el portal público y la bandeja municipal, siguiendo el estilo visual existente.

## Capabilities

### New Capabilities

- `digital-enrollment`: acceso ciudadano por DNI y OTP, inscripción digital, revalidación digital, gestión documental, revisión municipal, seguimiento de solicitudes, auditoría del proceso y notificaciones de eventos del trámite.

### Modified Capabilities

None.

## Impact

- Se crearán nuevas entidades en `Proyecto/Modules/InscripcionDigital/`: `SolicitudInscripcion`, `SolicitudRevalidacion`, `DocumentoAdjunto`, `SesionCiudadana`, `BitacoraInscripcionDigital` y los enums correspondientes.
- Se registrarán las nuevas entidades en `Proyecto/Data/AppDbContext.cs` y se generará una nueva migración EF Core.
- Se crearán controladores nuevos en `Proyecto/Controllers/`: `InscripcionController` (acceso público) y `SolicitudesController` (acceso autenticado municipal).
- Se crearán vistas Razor en `Proyecto/Views/Inscripcion/` y `Proyecto/Views/Solicitudes/`.
- Se actualizará `Proyecto/Program.cs` para registrar los nuevos servicios.
- Se actualizará `Proyecto/appsettings.json` con las secciones de configuración del nuevo módulo.
- Se actualizará `Proyecto/Views/Shared/_Layout.cshtml` para incorporar la navegación al portal ciudadano.
- No se modificarán los servicios existentes de beneficiarios, revalidación, duplicados, notificaciones ni auditoría.
- No se creará un segundo `AppDbContext` ni un segundo padrón de beneficiarios.
- No se otorgarán roles Identity a los ciudadanos.
- Se crearán pruebas xUnit en `Proyecto.Tests/` para los nuevos servicios y controladores.
