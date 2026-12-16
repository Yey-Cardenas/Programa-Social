# Resumen ejecutivo

## Identificación

- **Proyecto:** Sistema de Gestión de Programas Sociales de Huamanga.
- **Curso:** Arquitectura de Software (IS-488), semestre 2026-II.
- **Autora:** Cárdenas García, Yery May.
- **Institución contextual:** Municipalidad Provincial de Huamanga.
- **Estado:** aplicación web implementada y preparada para demostración; despliegue Azure no acreditado por evidencia de infraestructura.

## Contexto y problema

El proyecto aborda la gestión centralizada del padrón de beneficiarios de los programas Vaso de Leche y Comedores Populares. Los problemas considerados son duplicidad de DNI entre comités, datos históricos sin depurar, baja visibilidad de la cobertura, operación con conectividad limitada y ausencia de un canal ciudadano digital.

## Objetivo y solución

El objetivo general es proporcionar una plataforma que permita administrar el padrón con trazabilidad, integridad y visibilidad. La solución implementada es un monolito modular desarrollado con ASP.NET Core MVC sobre .NET 10. Utiliza Razor, Bootstrap, Entity Framework Core 10, Microsoft SQL Server, ASP.NET Core Identity y capacidades PWA.

## Funcionalidades principales

- Administración de beneficiarios, comités y cuentas de dirigentes.
- Detección y resolución de posibles duplicados.
- Importación histórica mediante staging y aprobación controlada.
- Revalidación periódica y notificaciones internas.
- Reportes de cobertura y exportación a CSV.
- Registro de beneficiarios offline con sincronización.
- Inscripción y revalidación digital para ciudadanos mediante OTP.
- Autorización por roles y alcance por comité.
- Auditoría de operaciones sensibles.
- API REST documentada con Swagger.

## Estado verificable

La ejecución realizada obtuvo **93 pruebas xUnit superadas**. La prueba E2E Playwright/NUnit no pudo ejecutarse porque `http://localhost:5288` no estaba disponible al iniciar la prueba. La suite por sí sola no demuestra un despliegue en Azure. No se encontró evidencia verificable de un App Service, Azure SQL Database, URL pública, GitHub Actions ni proceso CI/CD en el repositorio.

## Riesgos principales

La clave OTP de producción no dispone de un valor definido en `appsettings.json`; el arranque fuera de desarrollo exige configurarla. La ruta local de documentos no es portable como almacenamiento de producción. También requiere verificarse el estado real de Telesign y el uso efectivo de las cadenas de conexión externas. Estos puntos están registrados como pendientes hasta contar con configuración o evidencia adicional.

**Palabras clave:** ASP.NET Core; padrón único; beneficiarios; Entity Framework Core; PWA; Microsoft Azure.
