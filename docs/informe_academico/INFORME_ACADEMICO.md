# INFORME ACADÉMICO INTEGRAL

## Sistema de Gestión de Programas Sociales de Huamanga

> Documento generado mediante análisis del repositorio, sin modificar código fuente.

---

## Portada

- **Universidad:** [Pendiente de información]
- **Facultad:** [Pendiente de información]
- **Escuela profesional:** Ingeniería de Sistemas
- **Título:** Sistema de Gestión de Programas Sociales de Huamanga con despliegue en Microsoft Azure
- **Autor:** Cárdenas García, Yery May
- **Asesor:** [Pendiente de información]
- **Asignatura:** Arquitectura de Software (IS-488)
- **Lugar:** Huamanga, Ayacucho, Perú
- **Año:** 2026

---

# Resumen

El proyecto desarrolla una aplicación web centralizada para gestionar el padrón de beneficiarios de los programas Vaso de Leche y Comedores Populares de la Municipalidad Provincial de Huamanga. El problema aborda duplicidad de beneficiarios, padrones históricos sin depurar, baja visibilidad de cobertura y falta de canales digitales. La solución utiliza un monolito modular ASP.NET Core MVC sobre .NET 10, vistas Razor, Bootstrap, Entity Framework Core 10, SQL Server, Identity y PWA.

Las funcionalidades incluidas abarcan beneficiarios, comités, dirigentes, duplicados, staging CSV, revalidaciones, notificaciones, reportes, registro offline y solicitudes digitales con OTP. La ejecución verificó 93 pruebas xUnit superadas. Una prueba E2E falló porque el servidor no estaba disponible en `localhost:5288`. No se encontró evidencia suficiente de despliegue Azure. Por ello, el estado de Azure permanece pendiente de verificación.

**Palabras clave:** ASP.NET Core, beneficiarios, padrón único, SQL Server, PWA, Microsoft Azure.

# Abstract

This project develops a centralized web application for managing beneficiary records for social programs operated in Huamanga. It addresses duplicate registrations, uncleaned historical records, limited coverage visibility, and the lack of digital citizen services. The implementation uses a modular ASP.NET Core MVC monolith on .NET 10, Razor views, Bootstrap, Entity Framework Core 10, SQL Server, Identity, and PWA capabilities.

Implemented modules include beneficiaries, committees, leaders, duplicate detection, CSV staging, revalidation, notifications, reports, offline registration, and digital enrollment with OTP. A test run passed 93 xUnit tests; one Playwright/NUnit E2E test failed because the local application was unavailable. Azure deployment could not be confirmed from repository evidence.

**Keywords:** ASP.NET Core, beneficiaries, unique registry, SQL Server, PWA, Microsoft Azure.

# CAPÍTULO I. GENERALIDADES DEL PROYECTO

## 1.1 Introducción

El sistema transforma procesos manuales o dispersos en una plataforma web centralizada que mantiene registros de beneficiarios y permite su revisión administrativa. El análisis se basa en controladores, modelos, servicios, migraciones, pruebas y documentación existente.

## 1.2 Antecedentes

El repositorio documenta padrones históricos almacenados en Excel o papel, duplicidad entre comités y necesidad de cobertura verificable. OpenSpec mantiene propuestas, requisitos y tareas de módulos implementados.

## 1.3 Contexto

La solución corresponde a la Municipalidad Provincial de Huamanga y gestiona el Vaso de Leche y Comedores Populares. Los actores son dirigentes de comité, personal municipal y ciudadanos.

## 1.4 Problema

La falta de un padrón único impide evitar inscripciones activas duplicadas, depurar datos históricos y conocer cobertura por zona. Asimismo, la operación rural puede requerir trabajo con conectividad limitada.

## 1.5 Formulación

¿Cómo diseñar y implementar una plataforma web segura que permita administrar beneficiarios, validar duplicados, depurar cargas, apoyar revalidaciones y ofrecer canal ciudadano sin perder trazabilidad?

## 1.6 Justificación

La centralización reduce duplicidad, mejora control administrativo y permite auditar cambios. La arquitectura modular facilita separar reglas sin adoptar microservicios innecesarios para el alcance.

## 1.7 Objetivo general

Implementar una plataforma web para gestionar con trazabilidad, integridad y visibilidad el padrón de beneficiarios de los programas sociales municipales.

## 1.8 Objetivos específicos

- Mantener unicidad operativa de DNI en registros activos.
- Depurar datos históricos mediante staging.
- Reportar cobertura por comité.
- Gestionar revalidaciones y notificaciones.
- Atender solicitudes digitales de ciudadanos.
- Registrar auditoría y controlar roles.
- Permitir operación offline parcial.

## 1.9 Alcance y limitaciones

El alcance implementado incluye módulos municipales y ciudadanos. No se verificaron integración RENIEC/SISFOH, un gateway SMS real, Azure, georreferenciación completa, ni exportación PDF/Excel integral.

# CAPÍTULO II. MARCO TEÓRICO Y TECNOLÓGICO

## 2.1 Ingeniería de software

El proyecto aplica separación por responsabilidades, pruebas, patrones y documentación de requisitos. OpenSpec se usa como especificación de cambios.

## 2.2 Sistema de información

Un sistema de información transforma datos personales y operativos en registros consultables y trazables. Las entidades representan beneficiarios, comités, programas, solicitudes y auditoría.

## 2.3 Aplicaciones web

ASP.NET Core MVC separa rutas, controladores, modelos y vistas. Razor genera HTML del servidor y Bootstrap aporta presentación adaptable.

## 2.4 Arquitectura

Se emplea monolito modular: un proceso desplegable con módulos funcionales definidos y acceso central a datos.

## 2.5 Cliente-servidor

El navegador solicita rutas MVC o API; el servidor aplica Identity, reglas y EF Core; SQL Server persiste el estado.

## 2.6 Backend y frontend

C# implementa lógica y acceso a datos. HTML, CSS y JavaScript implementan la interfaz; PWA aporta manifest y service worker.

## 2.7 Framework y tecnologías

Las versiones reales son .NET 10, ASP.NET Core MVC, EF Core 10, ASP.NET Core Identity, SQL Server, Swagger y xUnit.

## 2.8 Seguridad

Identity, cookies, roles, claims, políticas y filtros protegen el acceso. El OTP ciudadano usa HMACSHA256 y una clave configurable.

## 2.9 Computación en nube

Azure se considera como plataforma de publicación, pero no existe evidencia verificable de recursos creados.

# CAPÍTULO III. ANÁLISIS Y DISEÑO

## 3.1 Usuarios y actores

- `DirigenteComite`: administra datos de su comité.
- `PersonalSubGerencia`: supervisa, aprueba y revisa.
- Ciudadano: presenta solicitudes y consulta seguimiento.

## 3.2 Módulos

Se documentan autenticación, beneficiarios, comités, duplicados, staging, revalidación, notificaciones, reportes e inscripción digital.

## 3.3 Requerimientos

Los requerimientos existentes incluyen padrón, duplicados, inactivación, auditoría, revalidación, reportes, staging, roles y portal ciudadano. La trazabilidad real está en [MATRIZ_TRAZABILIDAD.md](MATRIZ_TRAZABILIDAD.md).

## 3.4 Arquitectura

La arquitectura general y los diagramas se encuentran en [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md) y [DIAGRAMAS_UML.md](DIAGRAMAS_UML.md).

## 3.5 Base de datos

El modelo incluye Identity, comité, beneficiario, programa, historial, revalidación, duplicado, staging, solicitudes y documentos. Los detalles están en [MODELO_BASE_DATOS.md](MODELO_BASE_DATOS.md).

# CAPÍTULO IV. DESARROLLO E IMPLEMENTACIÓN

## 4.1 Configuración

`Proyecto.csproj` define `net10.0` y paquetes Identity, EF Core SQL Server, Swagger y criptografía. `Program.cs` configura DI, cookies, autorización, caché, compresión, Identity y rutas.

## 4.2 Backend

Los controladores orquestan solicitudes. Los servicios contienen reglas de beneficiarios, staging, duplicados, revalidación, notificaciones y inscripción. Unit of Work y repositorio abstraen persistencia.

## 4.3 Frontend

Razor organiza vistas por módulos. Los layouts municipales y ciudadanos usan Bootstrap y JavaScript local. El service worker proporciona recursos PWA.

## 4.4 Seguridad

Los roles se siembran al iniciar. Las solicitudes fuera de desarrollo exigen clave OTP. Los cookies utilizan `SameAsRequest`. El filtro de cuenta controla estado y cambio obligatorio de contraseña.

## 4.5 Base de datos

EF Core utiliza migraciones desde la creación inicial hasta inscripción digital y subsanación. LocalDB se usa en desarrollo.

# CAPÍTULO V. PRUEBAS

La matriz completa está en [MATRIZ_PRUEBAS.md](MATRIZ_PRUEBAS.md). Se ejecutó `dotnet test Proyecto.slnx --no-restore`:

- `Proyecto.Tests`: 93 superadas.
- `Proyecto.E2ETests`: 1 fallida por conexión rechazada.
- k6: no ejecutado.

No se atribuyen cifras de rendimiento posteriores a mediciones no realizadas.

# CAPÍTULO VI. EVALUACIÓN

La aplicación tiene un conjunto amplio de módulos implementados. Las funcionalidades no comprobadas son despliegue Azure, producción, integración real SMS, monitorización y exportaciones adicionales. La matriz de cumplimiento se encuentra en [MATRIZ_TRAZABILIDAD.md](MATRIZ_TRAZABILIDAD.md).

# CAPÍTULO VII. DESPLIEGUE EN AZURE

El repositorio contiene referencias compatibles con Azure App Service y Azure SQL Database, pero no evidencia verificable de recursos publicados. [DESPLIEGUE_AZURE.md](DESPLIEGUE_AZURE.md) y [ARQUITECTURA_AZURE.md](ARQUITECTURA_AZURE.md) separan lo configurado, lo propuesto y lo pendiente.

# CAPÍTULO VIII. CONCLUSIONES Y RECOMENDACIONES

## 8.1 Conclusiones

- El proyecto aborda una necesidad administrativa concreta mediante una aplicación modular real.
- Se implementaron los principales módulos de padrón, staging, duplicados, revalidación, portal ciudadano y PWA.
- La implementación emplea Identity, EF Core y SQL Server coherentemente.
- Las pruebas unitarias xUnit ofrecen evidencia de 93 casos superados.
- El E2E no pudo comprobar navegación porque el servidor no estaba activo.
- No se puede afirmar que el sistema esté desplegado en Azure sin URL, recurso, logs o pipeline.

## 8.2 Recomendaciones

- Completar secretos y variables de producción.
- Seleccionar Azure App Service y Azure SQL o confirmar infraestructura existente.
- Integrar Key Vault, HTTPS y almacenamiento persistente.
- Levantar Playwright y k6.
- Añadir observabilidad y copias de seguridad.
- Revisar permisos, datos personales y retención.
- Actualizar toda documentación histórica a .NET 10.

# REFERENCIAS

Consultar [REFERENCIAS_BIBLIOGRAFICAS.md](REFERENCIAS_BIBLIOGRAFICAS.md).

# ANEXOS

- Arquitectura: [ARQUITECTURA_SISTEMA.md](ARQUITECTURA_SISTEMA.md)
- UML: [DIAGRAMAS_UML.md](DIAGRAMAS_UML.md)
- Base de datos: [MODELO_BASE_DATOS.md](MODELO_BASE_DATOS.md)
- Trazabilidad: [MATRIZ_TRAZABILIDAD.md](MATRIZ_TRAZABILIDAD.md)
- Pruebas: [MATRIZ_PRUEBAS.md](MATRIZ_PRUEBAS.md)
- Azure: [DESPLIEGUE_AZURE.md](DESPLIEGUE_AZURE.md)
- Producción: [PRUEBAS_PRODUCCION.md](PRUEBAS_PRODUCCION.md)
- Análisis técnico: [ANALISIS_TECNICO.md](ANALISIS_TECNICO.md)
- Pendientes: [PENDIENTES_Y_MEJORAS.md](PENDIENTES_Y_MEJORAS.md)
