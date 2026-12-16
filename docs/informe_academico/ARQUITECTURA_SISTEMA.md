# Arquitectura del sistema

## 1. Vista general

La aplicación es un monolito modular basado en ASP.NET Core MVC. Los actores utilizan vistas Razor y controladores HTTP; los controladores delegan la lógica a servicios; los servicios usan Unit of Work y repositorios; Entity Framework Core persiste en SQL Server.

```mermaid
flowchart LR
  Ciu["Ciudadano"] --> Portal["Portal ciudadano"]
  Dir["Dirigente de comité"] --> Trab["Portal de trabajadores"]
  Personal["Personal de Subgerencia"] --> Trab

  Portal --> MVC["ASP.NET Core MVC"]
  Trab --> MVC
  MVC --> Ctrl["Controladores"]
  Ctrl --> Serv["Servicios de módulos"]
  Serv --> Uow["Unit of Work / Repositorio"]
  Uow --> EF["Entity Framework Core"]
  EF --> DB[("SQL Server")]

  Serv --> Telesign["Telesign en producción"]
  Serv --> Archivos["Almacenamiento local de documentos"]
```

## 2. Capas

| Capa | Implementación | Responsabilidad |
|---|---|---|
| Presentación | Razor, Bootstrap, HTML/CSS/JS, PWA | Interfaces y navegación |
| Controladores | `Proyecto/Controllers` | Validación HTTP, autorización y orquestación |
| Dominio/aplicación | `Proyecto/Modules/*/Services` | Reglas y operaciones de negocio |
| Acceso a datos | `Proyecto/Data`, EF Core | Mapeo, consultas y transacciones |
| Seguridad | Identity, filtros, policies y claims | Identidad, sesión y alcance |
| Transversales | Auditoría, caché, compresión, PWA | Servicios compartidos |

## 3. Módulos implementados

| Módulo | Responsabilidad |
|---|---|
| Autenticación | Usuarios municipales, roles, claims y cambio de contraseña |
| Beneficiarios | CRUD, activación e inactivación del padrón |
| Comités | Gestión de comités y relación con dirigentes |
| Duplicados | Detección y resolución de coincidencias |
| Staging | Carga, validación y aprobación de CSV histórico |
| Revalidación | Ciclos periódicos de beneficiarios |
| Notificaciones | Cola y seguimiento de notificaciones |
| Reportes | Cobertura, caché y exportación |
| Inscripción digital | Solicitudes, OTP, documentos, seguimiento y subsanación |

## 4. Tecnologías

El proyecto usa C# y .NET 10, ASP.NET Core MVC, Razor, ASP.NET Core Identity, Entity Framework Core 10, SQL Server, Bootstrap, Swagger/Swashbuckle, xUnit, Playwright/NUnit y un service worker PWA.

## 5. Seguridad de la arquitectura

Los controladores restringen operaciones con atributos y políticas. El filtro `AccountStateFilter` centraliza comprobaciones de estado y cambio obligatorio de contraseña. El servicio de OTP usa HMACSHA256 en el flujo ciudadano. En producción, `TelesignSmsSender` reemplaza al simulador. Las cookies se fijan con la política `SameAsRequest`, y el arranque exige una clave OTP de al menos 32 bytes fuera de desarrollo.

## 6. Persistencia

`AppDbContext` hereda de `IdentityDbContext<ApplicationUser>` y reúne las entidades municipales y ciudadanos. Las migraciones EF Core están en `Proyecto/Data/Migrations`. La configuración de desarrollo apunta a LocalDB; no hay una cadena de producción verificable en el repositorio.

## 7. Límites y decisiones

- No se implementó una arquitectura distribuida.
- SQL Server, y no PostgreSQL ni otro motor, es la base de datos prevista.
- Las notificaciones SMS reales dependen de la configuración del entorno.
- Azure SQL Database y Azure App Service aparecen como referencias técnicas o candidatas, pero no como recursos probados.
