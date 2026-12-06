# DOCUMENTACIÓN TÉCNICA COMPLETA
## Sistema de Gestión de Beneficiarios
### Municipalidad Provincial de Huamanga

**Versión:** 1.0  
**Fecha:** 2026-12-03  
**Estado:** Fase 4 completada — Preparada para demostración  
**Repositorio:** `c:\Programa Social`  
**Curso:** Arquitectura de Software (IS-488) — Semestre 2026-II  
**Integrantes:** Cárdenas García, Yery May 

---

## ÍNDICE DE CONTENIDOS

- [Capítulo I. Información General](#capítulo-i-información-general)
- [Capítulo II. Arquitectura y Tecnologías](#capítulo-ii-arquitectura-y-tecnologías)
- [Capítulo III. Desarrollo por Fases](#capítulo-iii-desarrollo-por-fases)
- [Capítulo IV. Descripción Funcional de los Módulos](#capítulo-iv-descripción-funcional-de-los-módulos)
- [Capítulo V. Base de Datos](#capítulo-v-base-de-datos)
- [Capítulo VI. Seguridad](#capítulo-vi-seguridad)
- [Capítulo VII. Pruebas y Resultados](#capítulo-vii-pruebas-y-resultados)
- [Capítulo VIII. Limitaciones y Pendientes](#capítulo-viii-limitaciones-y-pendientes)
- [Capítulo IX. Guía de Instalación y Ejecución](#capítulo-ix-guía-de-instalación-y-ejecución)
- [Capítulo X. Guía de Demostración](#capítulo-x-guía-de-demostración)
- [Capítulo XI. Conclusiones y Recomendaciones](#capítulo-xi-conclusiones-y-recomendaciones)
- [Apéndice A. Especificaciones OpenSpec](#apéndice-a-especificaciones-openspec)
- [Apéndice B. Estructura de Archivos Clave](#apéndice-b-estructura-de-archivos-clave)
- [Apéndice C. Glosario de Términos Técnicos](#apéndice-c-glosario-de-términos-técnicos)

---

## CAPÍTULO I. INFORMACIÓN GENERAL

### 1.1 Nombre del proyecto

**Sistema de Gestión de Programas Sociales de Huamanga**  
*Nombre interno de la solución:* `Proyecto` (nombre de archivo `.csproj`)

### 1.2 Descripción

Aplicación web centralizada para digitalizar y gestionar el padrón de beneficiarios del **Programa del Vaso de Leche** y los **Comedores Populares** de la Municipalidad Provincial de Huamanga. El sistema permite al personal municipal y a los dirigentes de comité registrar, validar y mantener actualizado el padrón de beneficiarios. Incluye un canal ciudadano digital (módulo de Inscripción Digital) para que los ciudadanos presenten solicitudes de inscripción y de revalidación de forma autónoma.

### 1.3 Problemática que aborda

- **Duplicidad de beneficiarios:** una misma persona puede cobrar doble ración en distintos comités por falta de cruce de datos.
- **Padrones históricos sin depurar:** información en hojas de cálculo y registros en papel que no han pasado por validación.
- **Cobertura sin visibilidad:** el personal municipal carece de reportes consolidados por comité y programa.
- **Acceso a zonas rurales con baja conectividad:** los dirigentes necesitan operar el registro sin conexión permanente.
- **Sin canal ciudadano:** los ciudadanos no pueden presentar solicitudes de inscripción o revalidación de forma digital.

### 1.4 Objetivo general

Proporcionar una plataforma web que permita a la Municipalidad Provincial de Huamanga gestionar con trazabilidad, integridad y visibilidad el padrón de beneficiarios de los programas sociales Vaso de Leche y Comedores Populares.

### 1.5 Objetivos específicos

1. Mantener un padrón único de beneficiarios sin inscripciones activas duplicadas por DNI.
2. Depurar padrones históricos mediante un flujo de importación controlada con validación previa.
3. Ofrecer reportes de cobertura consolidados por comité y programa exportables en CSV.
4. Proveer un portal ciudadano con autenticación por OTP para inscripción y revalidación digital.
5. Gestionar revalidaciones periódicas de beneficiarios (ciclo de 6 meses) con notificaciones.
6. Mantener auditoría completa de altas, modificaciones e inactivaciones en el padrón.
7. Permitir el registro offline de beneficiarios desde dispositivos con conectividad limitada (PWA).

### 1.6 Alcance del sistema

| Incluido | Excluido |
|---|---|
| Gestión del padrón (alta, edición, inactivación) | Integración con RENIEC o SISFOH |
| Portal ciudadano con OTP para inscripción y revalidación | Microservicios o arquitectura distribuida |
| Importación depurada de padrones históricos (CSV) | Node, Express, Prisma, React, PostgreSQL, Azure SQL |
| Reportes de cobertura por comité y programa | Envío real de SMS/WhatsApp (usar simulador) |
| Revalidación periódica automatizada | Administración de pagos o transferencias |
| Gestión de comités y cuentas de dirigentes | Integración con sistemas financieros municipales |
| PWA para registro offline | RENIEC o SISFOH como fuentes de datos en línea |
| Detección y gestión de duplicados | |
| Bitácora de inscripción digital | |

### 1.7 Beneficiarios del sistema

| Actor | Descripción |
|---|---|
| **Dirigente de Comité** (`DirigenteComite`) | Registra y consulta beneficiarios de su comité, puede registrar offline |
| **Personal de la Subgerencia** (`PersonalSubGerencia`) | Supervisa todo el padrón, resuelve duplicados, aprueba importaciones, gestiona revalidaciones y solicitudes digitales |
| **Ciudadano** | Presenta solicitudes de inscripción o revalidación a través del portal público mediante OTP |

> Los ciudadanos no tienen cuenta en el sistema Identity. Se identifican con DNI y código OTP para el portal de inscripción digital.

### 1.8 Contexto institucional

- **Institución:** Municipalidad Provincial de Huamanga, Ayacucho, Perú
- **Programas gestionados:** Vaso de Leche y Comedores Populares
- **Contexto académico:** Proyecto de Arquitectura de Software (IS-488), Semestre 2026-II
- **Restricción tecnológica:** Stack obligatorio C# / ASP.NET Core MVC (.NET 10), EF Core 10, SQL Server, Bootstrap. No usar Node, Express, Prisma, React, PostgreSQL, Azure SQL ni microservicios.

---

## CAPÍTULO II. ARQUITECTURA Y TECNOLOGÍAS

### 2.1 Patrón arquitectónico

El sistema usa un **monolito modular** con el patrón **MVC (Modelo-Vista-Controlador)**. La decisión está documentada en `openspec/config.yaml` y en `arquitectura/enfoque-arquitectonico.md`.

**Justificación del monolito modular:**
- Reduce la complejidad operativa frente a microservicios para el alcance del proyecto.
- Permite organizar funcionalidades en módulos con responsabilidades definidas sin acoplamiento innecesario.
- Facilita el despliegue en un único proceso y base de datos.
- Los módulos pueden evolucionar de forma independiente dentro de la misma aplicación.

**Flujo de comunicación entre capas:**

```
Usuario → Vista Razor → Controlador MVC → Servicio de Negocio
         → Unit of Work / Repositorio → Entity Framework Core → SQL Server
```

### 2.2 Stack tecnológico

| Tecnología | Versión | Uso |
|---|---|---|
| C# | 13 (.NET 10) | Lenguaje principal de desarrollo |
| .NET | 10.0 | Plataforma de ejecución |
| ASP.NET Core MVC | 10.0 | Framework web — controladores, vistas, routing |
| Razor / `.cshtml` | — | Vistas del lado del servidor |
| HTML5 + CSS3 + Bootstrap | — | Interfaz de usuario |
| Entity Framework Core | 10.0 | ORM — Code-First, migraciones, transacciones |
| Microsoft SQL Server LocalDB | 2019 / 2022 | Base de datos relacional (desarrollo) |
| ASP.NET Core Identity | 10.0 | Autenticación y gestión de usuarios municipales |
| IMemoryCache | — | Caché en memoria para datos frecuentes |
| Swashbuckle / Swagger | 10.0 | Documentación interactiva de la API REST |
| xUnit | — | Framework de pruebas unitarias e integración |
| Coverlet | — | Cobertura de código |
| PWA / Service Worker | — | Registro offline y sincronización |
| HMACSHA256 | — | Firma del OTP de sesión ciudadana |

### 2.3 Paquetes NuGet principales

> Fuente: `c:\Programa Social\Proyecto\Proyecto.csproj`

| Paquete | Versión | Rol |
|---|---|---|
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 10.0.0 | Integración de Identity con EF Core |
| `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.0 | Proveedor SQL Server para EF Core |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.0 | Herramientas de scaffolding y migraciones |
| `Microsoft.EntityFrameworkCore.Tools` | 10.0.0 | CLI de EF Core (`dotnet ef`) |
| `Microsoft.OpenApi` | 2.7.5 | Modelos OpenAPI |
| `Swashbuckle.AspNetCore` | 10.0.0 | UI Swagger y generación de spec OpenAPI |
| `System.Security.Cryptography.Pkcs` | 11.0.0 | Criptografía para OTP (HMACSHA256) |

### 2.4 Estructura de carpetas

```
c:\Programa Social\
│
├── Proyecto\                         ← Proyecto web principal
│   ├── Controllers\                  ← 14 controladores MVC y API
│   │   ├── AccountController.cs
│   │   ├── AlertasController.cs
│   │   ├── BeneficiariosApiController.cs
│   │   ├── BeneficiariosController.cs
│   │   ├── ComitesController.cs
│   │   ├── DirigentesController.cs
│   │   ├── HomeController.cs
│   │   ├── ImportarController.cs
│   │   ├── InscripcionController.cs      ← Portal ciudadano (nuevo)
│   │   ├── NotificacionesController.cs
│   │   ├── OfflineController.cs
│   │   ├── ReportesController.cs
│   │   ├── RevalidacionController.cs
│   │   └── SolicitudesController.cs      ← Bandeja municipal (nuevo)
│   ├── Data\
│   │   ├── AppDbContext.cs               ← DbContext central
│   │   ├── Interfaces\                   ← IUnitOfWork, IRepository
│   │   ├── Migrations\                   ← 7 migraciones EF Core
│   │   └── UnitOfWork.cs
│   ├── Modules\                          ← 8 módulos funcionales
│   │   ├── Autenticacion\
│   │   ├── Beneficiarios\
│   │   ├── Comites\
│   │   ├── Duplicados\
│   │   ├── InscripcionDigital\           ← Módulo nuevo
│   │   ├── Notificaciones\
│   │   ├── Revalidacion\
│   │   ├── Reportes\
│   │   └── Staging\
│   ├── Shared\                           ← Servicios transversales
│   │   └── Auditoria\                    ← AuditoriaService, AuditEntry
│   ├── Views\                            ← Vistas Razor por controlador
│   ├── wwwroot\                          ← Estáticos, service worker, manifesto PWA
│   ├── Program.cs                        ← Composición DI y pipeline HTTP
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Proyecto.csproj
│
├── Proyecto.Tests\                   ← Suite de pruebas xUnit
│   ├── DomainServicesTests.cs
│   ├── InscripcionDigitalTests.cs
│   ├── InscripcionDigitalSubsanacionTests.cs
│   ├── InscripcionDigitalSeguridadTests.cs
│   ├── AccountControllerTests.cs
│   ├── BeneficiarioCreateViewTests.cs
│   ├── BeneficiariosApiTests.cs
│   ├── HomeControllerTests.cs
│   └── PwaResourceTests.cs
│
├── analisis-de-sistema\              ← Requisitos, actores, atributos de calidad
├── arquitectura\                     ← Decisiones arquitectónicas y diagramas C4
├── openspec\
│   ├── config.yaml                   ← Restricciones del stack
│   ├── specs\                        ← 13 especificaciones OpenSpec
│   └── changes\                      ← Change requests (digital-enrollment)
├── docs\                             ← Guías, checklists, evidencias
├── coverage\                         ← Reporte de cobertura HTML
└── coveragereport\                   ← Reporte de cobertura HTML alternativo
```

### 2.5 Patrón de comunicación entre capas

```
Solicitud HTTP
     │
     ▼
Controlador MVC (AccountStateFilter, [Authorize], [ValidateAntiForgeryToken])
     │
     ▼
Interfaz de Servicio (IBeneficiarioService, ISolicitudInscripcionService, etc.)
     │
     ▼
Implementación del Servicio (BeneficiarioService, SolicitudInscripcionService, etc.)
     │
     ├── IUnitOfWork / IRepository<T>
     │        │
     │        ▼
     │   AppDbContext (EF Core 10)
     │        │
     │        ▼
     │   Microsoft SQL Server
     │
     └── IAuditoriaService (AuditoriaService)
              │
              ▼
         HistorialCambios (tabla de auditoría del padrón)
```

> **Regla:** ningún controlador escribe directamente en `Beneficiarios`, `Revalidaciones` ni `HistorialCambios`. Toda escritura pasa por el servicio correspondiente.

### 2.6 Integración entre módulos

| Módulo origen | Módulo destino | Mecanismo | Propósito |
|---|---|---|---|
| `InscripcionDigital` | `Beneficiarios` | Llama `BeneficiarioService.RegistrarAsync` | Crear beneficiario al aprobar inscripción |
| `InscripcionDigital` | `Revalidacion` | Llama `RevalidacionService.RevalidarAsync` | Completar ciclo al aprobar revalidación |
| `Beneficiarios` | `Duplicados` | Llama `DuplicateDetectionService` | Detectar DNI duplicado en altas |
| `Beneficiarios` | `Auditoria` | Llama `IAuditoriaService` | Registrar `HistorialCambio` en altas/ediciones/inactivaciones |
| `Revalidacion` | `Notificaciones` | Llama `INotificacionService` | Crear notificación de revalidación pendiente |
| `Revalidacion` | `Notificaciones` | Desvincula notificación activa | Al aprobar/completar revalidación |
| `Staging` | `Beneficiarios` | Llama `BeneficiarioService.RegistrarAsync` | Alta masiva al aprobar importación |
| `OfflineSync` (API) | `Beneficiarios` | Llama `BeneficiariosApiController` | Sincronizar registros offline |

> `InscripcionDigital` **no** llama directamente a `NotificacionesService` ni a `IAuditoriaService`. Solo `BeneficiarioService` invoca `IAuditoriaService` al crear el beneficiario.

---

## CAPÍTULO III. DESARROLLO POR FASES

### 3.1 Fase 1 — Diagnóstico y especificaciones

**Actividades realizadas:**
- Levantamiento de actores, historias de usuario y requisitos funcionales (RF-01 a RF-14 + RF-15/RF-16 para inscripción digital).
- Definición de atributos de calidad (AC-01 a AC-09) y requisitos no funcionales (RNF-01 a RNF-09).
- Selección del estilo arquitectónico: monolito modular MVC documentado en `arquitectura/enfoque-arquitectonico.md`.
- Elaboración de diagramas C4 (C1-Contexto, C2-Contenedores, C3-Componentes, C4-Código).
- Redacción de 13 especificaciones OpenSpec en `openspec/specs/`.
- Creación del `openspec/config.yaml` con restricciones obligatorias del stack.
- Consolidación de requisitos en `openspec/changes/archive/2026-11-27-consolidate-system-requirements/`.

**Artefactos producidos:**
- `analisis-de-sistema/` (8 documentos)
- `arquitectura/` (4 documentos + carpeta C4)
- `openspec/specs/` (13 especificaciones)

### 3.2 Fase 2 — Implementación del módulo InscripcionDigital

**Actividades realizadas:**

1. **Entidades y persistencia:** Se crearon `SolicitudInscripcion`, `SolicitudRevalidacion`, `DocumentoAdjunto`, `SesionCiudadana`, `BitacoraInscripcionDigital` y los enums `EstadoSolicitud` (6 estados) / `EstadoDocumento` (4 estados). Se generó y aplicó la migración `20261203210315_ModuloInscripcionDigital`.

2. **Servicios:**
   - `SesionCiudadanaService`: sesión con token UUID, hash HMACSHA256 del OTP, control de intentos en DB.
   - `SolicitudInscripcionService`: presentar (transacción serializable), aprobar, observar, rechazar, subsanar.
   - `SolicitudRevalidacionService`: presentar, aprobar (delega en `RevalidacionService.RevalidarAsync`), observar, rechazar, subsanar.
   - `DocumentoService`: validación por magic numbers (PDF/JPEG/PNG), almacenamiento UUID fuera de `wwwroot`.

3. **Controladores:** `InscripcionController` (portal público, 10+ acciones) y `SolicitudesController` (panel municipal, roles restrictivos).

4. **Vistas Razor:**
   - `Views/Inscripcion/`: `Index`, `VerificarOtp`, `Menu`, `NuevaInscripcion`, `Revalidacion`, `Seguimiento`, `ConsultarSeguimiento`, `MisSolicitudes`, `Subsanar`.
   - `Views/Solicitudes/`: `Index` (bandeja con contador), `DetalleInscripcion`, `DetalleRevalidacion`.

5. **Integración:** servicios registrados en `Program.cs`, configuración en `appsettings.json`.

6. **Pruebas:** 70/70 pruebas aprobadas al final de la Fase 2.

### 3.3 Fase 3 — Auditoría, seguridad y pruebas

**Mejoras de seguridad implementadas:**

| ID | Descripción | Archivo |
|---|---|---|
| 7.1 | OTP de desarrollo visible solo cuando `env.IsDevelopment()` | `InscripcionController.cs` |
| 7.2 | CSRF: `[ValidateAntiForgeryToken]` en todos los POST | `InscripcionController.cs`, `SolicitudesController.cs` |
| 7.3 | IDOR en documentos: verificación de DNI de sesión (ciudadano) y alcance de comité (municipal) | `SolicitudesController.cs` |
| 7.4 | Anti-enumeración de DNI: respuesta uniforme en `IngresarDni` | `InscripcionController.cs` |
| 7.5 | `SesionCiudadanaToken` documentado como campo de trazabilidad sin uso activo | Entidades |
| 7.6 | `ClaveSecreta` HMAC con placeholder correcto en `appsettings.json` | `appsettings.json` |
| 7.7 | Validación de tamaño de archivo (5 MB) en controlador antes de llamar al servicio | `InscripcionController.cs` |

**Mejoras de rendimiento:**
- `LimpiarSesionesExpiradasAsync` cambiado de `ToListAsync + RemoveRange` a `ExecuteDeleteAsync`.
- `ListarActivasAsync` usa `Include` con `AsNoTracking`.
- `DocumentoService.RutaBase` con fallback explícito cuando la configuración está vacía.

**Mejoras de lógica de negocio:**
- `AprobarAsync` inscripción: mensaje claro cuando `ComiteId` es null.
- `ListarPorDniAsync` devuelve todos los estados sin filtro (historial completo).
- Panel `DetalleInscripcion` y `DetalleRevalidacion`: estado `Observada` muestra panel de Rechazar.

**Nuevas pruebas (Fase 3):** 5 pruebas de seguridad en `InscripcionDigitalSeguridadTests.cs` (subsanación con DNI incorrecto, PNG válido, EXE disfrazado, límite de documentos, reemplazo sin contar contra el límite).

**Total pruebas al final de Fase 3:** 76/76 aprobadas (documentado en `docs/CHECKLIST_DEMOSTRACION.md`).

### 3.4 Fase 4 — Preparación de demostración

**Actividades realizadas:**

1. **DemoSeeder (`InscripcionDigital/Data/DemoSeeder.cs`):** siembra 8 escenarios de demostración con DNI ficticios de la serie `90xxxxxx`. Crea solicitudes en todos los estados del flujo (Presentada, Observada, Subsanada, Aprobada, Rechazada) y solicitudes de revalidación para 2 beneficiarios adicionales. Solo se ejecuta en entorno `Development`.

2. **`docs/GUIA_DEMOSTRACION.md`:** 7 escenarios detallados paso a paso con usuarios, URLs y resultados esperados.

3. **`docs/CHECKLIST_DEMOSTRACION.md`:** 50+ ítems verificables de infraestructura, portal ciudadano, panel municipal, revalidación, documentos, reportes y seguridad.

4. **Verificación final:** `dotnet build` sin errores, `dotnet test` con 76/76 pruebas aprobadas, `dotnet list package --vulnerable` con 0 vulnerabilidades.

---

## CAPÍTULO IV. DESCRIPCIÓN FUNCIONAL DE LOS MÓDULOS

### 4.1 Autenticación

**Propósito:** Autenticar a los usuarios municipales y aplicar el estado de la cuenta antes de permitir el acceso a funciones protegidas.  
**Especificación:** `openspec/specs/authentication/spec.md`

**Controladores:** `AccountController`  
**Servicios:** ASP.NET Core Identity, `AccountStateFilter` (filtro global de acción)  
**Entidades:** `ApplicationUser` (extiende `IdentityUser`), campos adicionales: `ComiteId`, `DebeCambiarContrasena`, `Activo`, `CreadoPorUsuarioId`, `ActualizadoPorUsuarioId`  
**Vistas:** `Views/Account/Login`, `Views/Account/ChangePassword`, `Views/Account/AccessDenied`

**Reglas de negocio clave:**
- Login acepta nombre de usuario o correo electrónico.
- Mensajes diferenciados: cuenta inactiva, bloqueada o credenciales incorrectas.
- `AccountStateFilter` intercepta cada request: si `DebeCambiarContrasena = true`, redirige al cambio obligatorio antes de permitir cualquier acción protegida.
- El logout termina la sesión de Identity y redirige a Inicio.

---

### 4.2 Gestión de Beneficiarios

**Propósito:** Registrar y mantener un padrón municipal único y vigente de beneficiarios.  
**Especificación:** `openspec/specs/beneficiary-management/spec.md`

**Controladores:** `BeneficiariosController`  
**Servicios:** `IBeneficiarioService` → `BeneficiarioService`  
**Entidades:** `Beneficiario`, `Programa`, `HistorialCambio`  
**Vistas:** `Views/Beneficiarios/Index`, `Create`, `Edit`, `Historial`  
**Seeder:** `DevelopmentDataSeeder` (siembra 1 000 beneficiarios ficticios en desarrollo)

**Reglas de negocio clave:**
- DNI de exactamente 8 dígitos numéricos.
- No puede existir más de un `Beneficiario` activo con el mismo DNI (índice único filtrado `[Activo] = 1`).
- El alta llama a `DuplicateDetectionService`; si hay duplicado activo, crea `AlertaDuplicado` y no registra.
- Toda alta, edición o inactivación se registra en `HistorialCambio` via `IAuditoriaService`.
- La inactivación no elimina el registro; exige motivo de hasta 500 caracteres.
- `DirigenteComite` ve y opera solo los beneficiarios de su comité.

---

### 4.3 API REST de Beneficiarios

**Propósito:** Exponer operaciones REST para consultar y mantener beneficiarios, aplicando autorización por rol y alcance de comité.  
**Especificación:** `openspec/specs/beneficiary-api/spec.md`

**Controladores:** `BeneficiariosApiController`  
**Servicios:** `IBeneficiarioService`  
**DTOs:** `BeneficiarioDto`, `BeneficiarioFormViewModel`, `BeneficiarioInactivarDto`  
**Documentación:** Swagger/OpenAPI en `/swagger` (solo en Development)

**Endpoints principales:**

| Método | Ruta | Respuesta | Descripción |
|---|---|---|---|
| GET | `/api/beneficiarios` | 200 | Listar beneficiarios (con alcance) |
| GET | `/api/beneficiarios/{id}` | 200 / 404 | Obtener por ID |
| GET | `/api/beneficiarios/por-dni/{dni}` | 200 / 404 | Obtener por DNI |
| POST | `/api/beneficiarios` | 201 / 400 / 409 | Crear (con `Idempotency-Key`) |
| PUT | `/api/beneficiarios/{id}` | 204 / 400 / 404 | Actualizar |
| PATCH | `/api/beneficiarios/{id}/inactivar` | 204 / 400 / 404 | Inactivar |

**Reglas de negocio clave:**
- Requiere autenticación (`[Authorize]`) y uno de los dos roles.
- `DirigenteComite` está limitado a su comité por el handler `ComiteAccessHandler`.
- `Idempotency-Key` (UUID) permite reintentos seguros desde el cliente offline. Mismo key + mismo contenido → devuelve resultado original. Mismo key + contenido diferente → 409.

---

### 4.4 Gestión de Comités

**Propósito:** Administrar comités municipales y conservar sus relaciones con beneficiarios y dirigentes.  
**Especificación:** `openspec/specs/committee-management/spec.md`

**Controladores:** `ComitesController`  
**Servicios:** Acceso directo via `IUnitOfWork`/`AppDbContext` (sin servicio dedicado)  
**Entidades:** `Comite` (campos: `Id`, `Nombre`, `Activo`, `CreadoPorUsuarioId`, `ActualizadoPorUsuarioId`)  
**Vistas:** `Views/Comites/Index`, `Create`, `Edit`

**Reglas de negocio clave:**
- Solo `PersonalSubGerencia` puede crear, editar y desactivar comités.
- El nombre de comité es único (índice `UNIQUE` en `Nombre`).
- La desactivación no elimina el registro; marca `Activo = false`.
- Un comité inactivo no puede usarse para nuevas inscripciones ni cuentas de dirigente.

---

### 4.5 Cuentas de Dirigentes

**Propósito:** Administrar las cuentas de dirigentes y vincular cada cuenta con el comité que puede gestionar.  
**Especificación:** `openspec/specs/leader-accounts/spec.md`

**Controladores:** `DirigentesController`  
**Servicios:** `DirigenteAccountService`  
**Entidades:** `ApplicationUser` (con `ComiteId`, `DebeCambiarContrasena`)  
**Vistas:** `Views/Dirigentes/Index`, `Create`

**Reglas de negocio clave:**
- Solo `PersonalSubGerencia` crea cuentas de dirigente.
- La cuenta se crea con contraseña temporal de 12 caracteres y `DebeCambiarContrasena = true`.
- En el primer login, `AccountStateFilter` obliga el cambio de contraseña antes de acceder a otras funciones.
- Personal municipal puede restablecer la contraseña de un dirigente (genera nueva contraseña temporal).
- Personal municipal puede desactivar cuentas de dirigente sin eliminarlas.

---

### 4.6 Detección de Duplicados

**Propósito:** Evitar inscripciones activas duplicadas y dar al personal municipal un flujo de revisión.  
**Especificación:** `openspec/specs/duplicate-detection/spec.md`

**Controladores:** `AlertasController`  
**Servicios:** `IDuplicateDetectionService` → `DuplicateDetectionService`, `IAlertasDuplicadosService` → `AlertasDuplicadosService`  
**Entidades:** `AlertaDuplicado`  
**Vistas:** `Views/Alertas/Index`

**Reglas de negocio clave:**
- Se considera duplicado un DNI asociado a un beneficiario activo en cualquier comité (no solo el del solicitante).
- Si el DNI coincide solo con beneficiarios inactivos, el registro puede continuar.
- Al detectar duplicado: no se crea el beneficiario; se crea `AlertaDuplicado` con estado `Pendiente`.
- Solo `PersonalSubGerencia` puede resolver alertas como: `DuplicadoConfirmado` o `FalsoPositivo`.
- La resolución registra el usuario y la fecha UTC.

---

### 4.7 Revalidación Periódica

**Propósito:** Mantener vigente la información de los beneficiarios mediante revalidaciones periódicas.  
**Especificación:** `openspec/specs/periodic-revalidation/spec.md`

**Controladores:** `RevalidacionController`  
**Servicios:** `IRevalidacionService` → `RevalidacionService`, `RevalidacionBackgroundService` (hosted service)  
**Entidades:** `RevalidacionBeneficiario`, `EstadoRevalidacion`  
**Vistas:** `Views/Revalidacion/Index`  
**Configuración:** `Revalidacion:Meses = 6`, `Revalidacion:DiasGracia = 30`

**Reglas de negocio clave:**
- El intervalo predeterminado es 6 meses desde el alta o la última revalidación completa.
- Solo puede existir una `RevalidacionBeneficiario` pendiente por beneficiario (índice único filtrado `[Estado] = 0`).
- `RevalidacionBackgroundService` calcula pendientes de forma periódica (cada `Notificaciones:IntervaloMinutos`).
- La inactivación por revalidación vencida solo se permite después de cumplido el periodo de gracia (30 días).
- En modo Development, el botón **Simular vencimiento** permite forzar el vencimiento para demostración.
- Al aprobar una revalidación ciudadana: `SolicitudRevalidacionService.AprobarAsync` delega en `RevalidacionService.RevalidarAsync`.

---

### 4.8 Notificaciones

**Propósito:** Mantener informados a los beneficiarios mediante un canal externo de mensajería.  
**Especificación:** `openspec/specs/beneficiary-notifications/spec.md`

**Controladores:** `NotificacionesController`  
**Servicios:** `INotificacionService` → `NotificacionService`, `INotificacionesService` → `NotificacionesService`, `INotificador` → `NotificadorSimulado`  
**Entidades:** `Notificacion`, `NotificacionPendiente`, `EstadoNotificacion`  
**Vistas:** `Views/Notificaciones/Index`  
**Configuración:** `Notificaciones:IntervaloMinutos = 60`, `Notificaciones:SimularFallo = false`

**Reglas de negocio clave:**
- Máximo 200 notificaciones por ciclo de procesamiento.
- Una sola notificación por revalidación (índice único en `RevalidacionId`).
- Una sola notificación activa por beneficiario (índice único filtrado en `BeneficiarioActivoId`).
- El adaptador actual es `NotificadorSimulado`; en producción se debe registrar una implementación real de `INotificador`.
- Fallo en envío: conserva estado `Fallida` con fecha del último intento; permite hasta 3 reintentos (inicial + 3).
- Al completar la revalidación, se desvincularán las notificaciones activas asociadas.

---

### 4.9 Reportes de Cobertura

**Propósito:** Supervisar la cobertura activa y facilitar la distribución sustentada de recursos.  
**Especificación:** `openspec/specs/coverage-reporting/spec.md`

**Controladores:** `ReportesController`  
**Servicios:** `IReportesService` → `ReportesService`, `ReportCacheVersion`  
**Modelos:** `CoberturaReporte`, `CoberturaComite`, `CoberturaPrograma`, `CoberturaViewModel`  
**Vistas:** `Views/Reportes/Cobertura`

**Reglas de negocio clave:**
- Muestra conteos de beneficiarios activos e inactivos agrupados por comité y programa.
- Exportación a CSV codificado en UTF-8.
- `DirigenteComite` ve solo su comité en el reporte.
- `PersonalSubGerencia` ve todos los comités.
- `ReportCacheVersion` invalida el caché cuando cambian los datos del padrón.
- Visitantes anónimos en la página de inicio ven los campos del resumen en `null` (no se consulta el servicio de reportes).

---

### 4.10 Staging Histórico

**Propósito:** Depurar padrones históricos antes de incorporarlos al padrón principal.  
**Especificación:** `openspec/specs/historical-data-staging/spec.md`

**Controladores:** `ImportarController`  
**Servicios:** `IStagingService` → `StagingService`, `ImportacionCsvParser`, `ImportacionTexto`  
**Entidades:** `LoteImportacion`, `FilaImportacionStaging`, `EstadoLoteImportacion`, `EstadoFilaImportacion`  
**Vistas:** `Views/Importar/Index`, `Lote`

**Reglas de negocio clave:**
- Archivos CSV hasta 5 MB y 5 000 filas.
- La carga valida encabezados, formato de DNI, comité activo y duplicados dentro del archivo.
- Las filas inválidas se marcan con error; el padrón principal no se toca en la carga.
- La aprobación importa solo filas válidas, máximo 500 beneficiarios por lote.
- Si un DNI del lote ya está activo al momento de aprobar, toda la operación se revierte (transacción atómica).
- Un lote ya aprobado no puede aprobarse nuevamente.

---

### 4.11 Registro Offline

**Propósito:** Permitir el trabajo del dirigente en zonas sin conectividad confiable.  
**Especificación:** `openspec/specs/offline-beneficiary-registration/spec.md`

**Controladores:** `OfflineController`  
**Tecnología:** PWA (Service Worker + IndexedDB), `PwaStaticFiles` (content types personalizados)  
**Entidades:** `RegistroOfflineBeneficiario` (trazabilidad de idempotencia en servidor)  
**Vistas:** `Views/Offline/Pendientes`

**Reglas de negocio clave:**
- El Service Worker almacena registros en IndexedDB cuando no hay conexión.
- La cola de registros pendientes tiene UUID local por item para reintentos idempotentes.
- Al recuperar la conexión, sincroniza hasta 50 registros por ejecución.
- Si la API responde 409 (DNI duplicado o key reutilizada con distinto contenido), el registro se marca para revisión manual.
- Si la sesión expira (401), la cola se conserva y se solicita nuevo login.
- El cierre de sesión intenta borrar la cola local y la caché dinámica.

---

### 4.12 Inicio Público

**Propósito:** Presentar la página inicial a visitantes sin exponer cifras de beneficiarios o programas.  
**Especificación:** `openspec/specs/public-home/spec.md`

**Controladores:** `HomeController`  
**Servicios:** `IReportesService` (solo para usuarios autenticados)  
**Vistas:** `Views/Home/Index`, `Privacy`, `Views/Shared/Error`

**Reglas de negocio clave:**
- Visitantes anónimos ven la página con resumen en `null`; el controlador no llama al servicio de reportes.
- Usuarios autenticados ven los totales y desglose por comité.
- La barra de navegación muestra el enlace **Portal ciudadano** (`/Inscripcion`) visible para todos los visitantes.

---

### 4.13 Control de Acceso por Roles

**Propósito:** Restringir funciones e información según credenciales, rol y comité.  
**Especificación:** `openspec/specs/role-based-access/spec.md`

**Componentes:** `IdentityRoles.cs`, `ComiteAccessRequirement`, `ComiteAccessHandler`, `ApplicationUserClaimsPrincipalFactory`, `AccountStateFilter`  
**Roles definidos:**

| Constante | Valor | Capacidades |
|---|---|---|
| `IdentityRoles.DirigenteComite` | `"DirigenteComite"` | Gestión de beneficiarios de su comité, reportes de su comité, registro offline |
| `IdentityRoles.PersonalSubGerencia` | `"PersonalSubGerencia"` | Acceso total: padrón, comités, dirigentes, importación, alertas, revalidación, solicitudes digitales |

**Reglas de negocio clave:**
- `ComiteAccessRequirement` + `ComiteAccessHandler`: valida que `DirigenteComite` solo acceda a recursos de su comité registrado en el claim.
- `AccountStateFilter` (filtro global): intercepta cada solicitud autenticada. Si `DebeCambiarContrasena = true`, redirige a cambio obligatorio. Si la cuenta está inactiva, deniega acceso.
- La política `ComiteAccess` se aplica mediante `[Authorize(Policy = "ComiteAccess")]`.

---

### 4.14 Inscripción Digital *(módulo nuevo — Fase 2/3/4)*

**Propósito:** Proporcionar un canal digital para que los ciudadanos presenten solicitudes de inscripción y de revalidación sin crear cuentas en Identity.  
**Change request:** `openspec/changes/digital-enrollment/design.md` y `tasks.md`

**Controladores:** `InscripcionController` (público), `SolicitudesController` (roles municipales)  
**Servicios:**

| Interfaz | Implementación | Responsabilidad |
|---|---|---|
| `ISesionCiudadanaService` | `SesionCiudadanaService` | Sesión OTP: crear, verificar, limpiar |
| `ISolicitudInscripcionService` | `SolicitudInscripcionService` | Presentar, aprobar, observar, rechazar, subsanar inscripciones |
| `ISolicitudRevalidacionService` | `SolicitudRevalidacionService` | Presentar, aprobar, observar, rechazar, subsanar revalidaciones |
| `IDocumentoService` | `DocumentoService` | Guardar, cambiar estado, reemplazar, descargar documentos adjuntos |

**Entidades:**

| Entidad | Propósito |
|---|---|
| `SesionCiudadana` | Token UUID, hash HMAC del OTP, IP origen, intentos fallidos |
| `SolicitudInscripcion` | Solicitud de alta al padrón por ciudadano |
| `SolicitudRevalidacion` | Solicitud de revalidación por ciudadano |
| `DocumentoAdjunto` | Archivo adjunto a una solicitud (FK a inscripción o revalidación) |
| `BitacoraInscripcionDigital` | Historial de cambios de estado de cada solicitud |
| `EstadoSolicitud` | Enum: Presentada(0), Observada(1), Aprobada(2), Rechazada(3), EnSubsanacion(4), Subsanada(5) |
| `EstadoDocumento` | Enum: Cargado(0), Aceptado(1), Rechazado(2), Reemplazado(3) |

**Vistas:**

| Ruta | Vista | Acceso |
|---|---|---|
| `/Inscripcion` | `Index` — ingreso de DNI | Público |
| `/Inscripcion/VerificarOtp` | Validación del código OTP | Público |
| `/Inscripcion/Menu` | Menú de trámites | Con sesión ciudadana |
| `/Inscripcion/NuevaInscripcion` | Formulario de inscripción | Con sesión ciudadana |
| `/Inscripcion/Revalidacion` | Formulario de revalidación | Con sesión ciudadana |
| `/Inscripcion/MisSolicitudes` | Historial de solicitudes del ciudadano | Con sesión ciudadana |
| `/Inscripcion/Subsanar/{id}` | Formulario de subsanación | Con sesión ciudadana + DNI correcto |
| `/Inscripcion/Seguimiento` | Estado público de solicitud por número | Público |
| `/Solicitudes` | Bandeja de solicitudes municipal | `PersonalSubGerencia` / `DirigenteComite` |
| `/Solicitudes/DetalleInscripcion/{id}` | Detalle con bitácora y documentos | Roles municipales |
| `/Solicitudes/DetalleRevalidacion/{id}` | Ídem para revalidación | Roles municipales |

**Reglas de negocio clave:**
- El ciudadano no obtiene cuenta `ApplicationUser`. La sesión es independiente de Identity.
- OTP de 6 dígitos con vida de 10 minutos (configurable). Máximo 5 intentos fallidos.
- Respuesta uniforme al ingresar DNI (anti-enumeración).
- Índice único filtrado por estados activos: solo un trámite activo (Presentada/Observada/EnSubsanacion) por DNI.
- Documentos validados por magic numbers (PDF/JPEG/PNG), máximo 5 MB, máximo 5 documentos por solicitud.
- Los documentos se almacenan fuera de `wwwroot` con nombre UUID en disco.
- La subsanación se autoriza por DNI (no por token de sesión); el ciudadano puede abrir una nueva sesión.
- La aprobación de inscripción llama a `BeneficiarioService.RegistrarAsync`.
- La aprobación de revalidación llama a `RevalidacionService.RevalidarAsync`.
- OTP de desarrollo: solo visible en pantalla cuando `env.IsDevelopment()`.

---

## CAPÍTULO V. BASE DE DATOS

### 5.1 Contexto: AppDbContext

`AppDbContext` hereda de `IdentityDbContext<ApplicationUser>` y agrega 15 `DbSet<T>` propios del negocio.

**Archivo:** `c:\Programa Social\Proyecto\Data\AppDbContext.cs`

### 5.2 Entidades y campos principales

#### ApplicationUser (Identity + extensión)
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | string (GUID) | PK de Identity |
| `UserName` | string | Nombre de usuario |
| `Email` | string | Correo electrónico (único) |
| `ComiteId` | int? | FK → `Comites`; null para `PersonalSubGerencia` |
| `DebeCambiarContrasena` | bool | True → cambio obligatorio en próximo login |
| `Activo` | bool | Default `true`; false = cuenta desactivada |
| `CreadoPorUsuarioId` | string (max 450) | Auditoría de creación |
| `ActualizadoPorUsuarioId` | string (max 450) | Auditoría de modificación |

#### Comite
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK auto-incremento |
| `Nombre` | string (max 150) | UNIQUE |
| `Activo` | bool | Default `true` |
| `CreadoPorUsuarioId` | string (max 450) | Auditoría |
| `ActualizadoPorUsuarioId` | string (max 450) | Auditoría |

Relaciones: `HasMany(Beneficiarios)`, `HasMany(Dirigentes)` (FK con `DeleteBehavior.Restrict`)

#### Beneficiario
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `Dni` | string (max 8) | UNIQUE filtrado `[Activo] = 1` |
| `Nombres` | string (max 150) | Requerido |
| `Apellidos` | string (max 150) | Requerido |
| `Direccion` | string | Opcional |
| `ComiteId` | int | FK → `Comites` |
| `Activo` | bool | |
| `FechaAltaUtc` | DateTimeOffset | Default `SYSUTCDATETIME()` |

Relaciones: `HasMany(Programas)` (many-to-many), `HasMany(HistorialCambios)`

#### Programa
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `Nombre` | string (max 150) | |

#### HistorialCambio
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `BeneficiarioId` | int | FK → `Beneficiarios` |
| `UsuarioId` | string | ID del usuario responsable |
| `FechaUtc` | DateTimeOffset | Fecha UTC de la operación |
| `Operacion` | string (max 50) | "Alta", "Edicion", "Inactivacion" |
| `Motivo` | string (max 500) | Requerido |

#### RevalidacionBeneficiario
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `BeneficiarioId` | int | FK → `Beneficiarios`; UNIQUE filtrado `[Estado] = 0` |
| `Estado` | EstadoRevalidacion | Pendiente(0), Completa(1), etc. |
| `UsuarioId` | string (max 450) | Usuario que completó |
| `FechaProgramada` | DateTimeOffset | |
| `FechaCompletada` | DateTimeOffset? | |

#### AlertaDuplicado
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `Dni` | string (max 8) | Requerido |
| `NombresSolicitados` / `ApellidosSolicitados` | string (max 150) | |
| `BeneficiarioId` | int? | FK → beneficiario existente |
| `ComiteSolicitadoId` | int? | FK → comité del solicitante |
| `Estado` | EstadoAlerta | Pendiente, DuplicadoConfirmado, FalsoPositivo |
| `UsuarioReportaId` | string (max 450) | |
| `ResueltaPorUsuarioId` | string (max 450)? | |

Índice compuesto: `(Estado, CreadaUtc)`

#### Notificacion
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `BeneficiarioId` | int | FK |
| `RevalidacionId` | int? | FK UNIQUE (una notif por revalidación) |
| `BeneficiarioActivoId` | int? | UNIQUE filtrado `IS NOT NULL` |
| `Mensaje` | string (max 500) | |
| `Estado` | EstadoNotificacion | |
| `CreadaUtc` / `EnviadaUtc` | DateTimeOffset | |

#### LoteImportacion
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `UsuarioCargaId` | string (max 450) | |
| `Estado` | EstadoLoteImportacion | |
| `FechaCargaUtc` | DateTimeOffset | |

Índice compuesto: `(Estado, FechaCargaUtc)`

#### FilaImportacionStaging
| Campo | Tipo | Notas |
|---|---|---|
| `LoteImportacionId` | int | FK → `LotesImportacion` (Cascade) |
| `NumeroFila` | int | |
| `Dni` / `Nombres` / `Apellidos` / `Direccion` / `Comite` | nvarchar(max) | |
| `ComiteId` | int? | FK → `Comites` (Restrict) |
| `Estado` | EstadoFilaImportacion | |
| `MotivoError` | string (max 2000) | |

Índice único: `(LoteImportacionId, NumeroFila)`

#### RegistroOfflineBeneficiario
| Campo | Tipo | Notas |
|---|---|---|
| `UsuarioId` | string (max 450) | Requerido |
| `HuellaContenido` | string (max 64) | Hash de contenido para idempotencia |
| `BeneficiarioId` | int? | FK → `Beneficiarios` (Restrict) |

Índice único: `(UsuarioId, IdLocal)`

#### SesionCiudadana *(InscripcionDigital)*
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `Token` | string (GUID) | UNIQUE — valor de cookie |
| `Dni` | string (max 8) | |
| `OtpHash` | string (max 128) | HMACSHA256 del código OTP |
| `OtpExpiracion` | DateTimeOffset | Índice para limpieza |
| `IntentosFallidos` | int | Máx. `Otp:MaxIntentosFallidos` (default 5) |
| `Verificada` | bool | True tras primer OTP correcto |
| `Invalidada` | bool | True si se agotaron intentos |
| `IpOrigen` | string (max 45) | |
| `UserAgent` | string (max 500) | |

#### SolicitudInscripcion *(InscripcionDigital)*
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `Dni` | string (max 8) | UNIQUE filtrado `Estado IN (0,1,4)` |
| `Nombres` / `Apellidos` | string (max 150) | Requerido |
| `NumeroSeguimiento` | string (max 20) | UNIQUE |
| `Estado` | EstadoSolicitud | 6 valores |
| `ComiteId` | int? | FK → `Comites` |
| `ProgramaId` | int? | FK → `Programas` |
| `UsuarioRevisionId` | string (max 450)? | FK → `AspNetUsers` |
| `BeneficiarioAprobadoId` | int? | FK → `Beneficiarios` |
| `MotivoObservacion` | string (max 1000) | |
| `MotivoRechazo` | string (max 1000) | |
| `OtpVerificado` | bool | |
| `FechaPresentacion` / `FechaUltimaActividad` / `FechaResolucion` | DateTimeOffset | |

Índice compuesto: `(Estado, FechaPresentacion)`

#### SolicitudRevalidacion *(InscripcionDigital)*
Estructura similar a `SolicitudInscripcion`; reemplaza `Dni` como campo de búsqueda principal por `BeneficiarioId` (FK → `Beneficiarios`). Índice único filtrado: `BeneficiarioId` donde `Estado IN (0,1,4)`.

#### DocumentoAdjunto *(InscripcionDigital)*
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `SolicitudInscripcionId` | int? | FK (Cascade) |
| `SolicitudRevalidacionId` | int? | FK (Cascade) |
| `TipoDocumento` | string (max 50) | "DNI", "FotoDNI", etc. |
| `NombreOriginal` | string (max 255) | Nombre enviado por el usuario |
| `NombreEnDisco` | string (max 36) | UUID generado por el sistema |
| `RutaRelativa` | string (max 500) | Relativa a `Documentos:RutaBase` |
| `TipoContenido` | string (max 100) | MIME type detectado por magic number |
| `TamanioBytes` | long | |
| `Estado` | EstadoDocumento | 4 valores |
| `DocumentoReemplazadoId` | int? | FK self-referencing (Restrict) |

**Restricción CHECK:** `CK_DocumentoAdjunto_UnaFK` — exactamente una FK debe tener valor.

#### BitacoraInscripcionDigital *(InscripcionDigital)*
| Campo | Tipo | Notas |
|---|---|---|
| `Id` | int | PK |
| `TipoSolicitud` | TipoSolicitudBitacora | Inscripcion / Revalidacion |
| `SolicitudId` | int | ID de la solicitud (no FK referencial) |
| `EstadoAnterior` | EstadoSolicitud? | |
| `EstadoNuevo` | EstadoSolicitud | |
| `Actor` | string (max 450) | Usuario o `ciudadano:DNI` |
| `TipoActor` | TipoActorBitacora | Ciudadano / PersonalMunicipal |
| `Notas` | string (max 1000) | |
| `IpOrigen` | string (max 45) | |
| `FechaUtc` | DateTimeOffset | |

Índice compuesto: `(TipoSolicitud, SolicitudId, FechaUtc)`

### 5.3 Migraciones aplicadas

| Nombre | Propósito |
|---|---|
| `20261127123241_InitialCreate` | Tablas base: `Beneficiarios`, `Comites`, `Programas`, `HistorialCambios`, Identity |
| `20261128203249_GestionComitesYDirigentes` | Extensión de `ApplicationUser` con `ComiteId`, `DebeCambiarContrasena`, `Activo` |
| `20261129041915_AlertasDuplicados` | Tabla `AlertasDuplicados` y relaciones |
| `20261129105025_RevalidacionYNotificaciones` | `RevalidacionBeneficiario`, `Notificaciones` |
| `20261129113142_PwaRegistroOfflineIdempotente` | `RegistroOfflineBeneficiario` para idempotencia offline |
| `20261129134824_ImportacionStaging` | `LotesImportacion`, `FilasImportacionStaging` |
| `20261203210315_ModuloInscripcionDigital` | `SesionesCiudadanas`, `SolicitudesInscripcion`, `SolicitudesRevalidacion`, `DocumentosAdjuntos`, `BitacoraInscripcion` |

> **Total:** 7 migraciones. `ModuloInscripcionDigital` es la última y la más reciente.

### 5.4 Restricciones notables

| Restricción | Tabla | Descripción |
|---|---|---|
| Índice único filtrado | `Beneficiarios` | DNI único entre beneficiarios activos (`[Activo] = 1`) |
| Índice único filtrado | `SolicitudesInscripcion` | DNI único entre solicitudes activas (`Estado IN (0,1,4)`) — `UIX_SolicitudInscripcion_DniActiva` |
| Índice único filtrado | `SolicitudesRevalidacion` | Un trámite activo por beneficiario — `UIX_SolicitudRevalidacion_BeneficiarioActivo` |
| Índice único filtrado | `RevalidacionBeneficiario` | Una revalidación pendiente por beneficiario (`[Estado] = 0`) |
| Índice único filtrado | `Notificaciones` | Una notificación activa por beneficiario (`BeneficiarioActivoId IS NOT NULL`) |
| CHECK constraint | `DocumentosAdjuntos` | `CK_DocumentoAdjunto_UnaFK` — exactamente una FK con valor |
| Índice único | `Comites` | Nombre único |
| Índice único | `RegistroOfflineBeneficiario` | `(UsuarioId, IdLocal)` para idempotencia |
| Índice único | `SolicitudesInscripcion` | `NumeroSeguimiento` único |
| Transacción serializable | `PresentarAsync` (servicio) | Protección ante condición de carrera en solicitudes concurrentes |

---

## CAPÍTULO VI. SEGURIDAD

### 6.1 Autenticación del personal municipal

- **Mecanismo:** ASP.NET Core Identity con cookie de autenticación.
- **Controlador:** `AccountController` (login, logout, cambio de contraseña).
- **Cookie:** `Secure = Request.IsHttps` (en desarrollo HTTP es no-secure; en producción debe ser siempre secure).
- **Sesión:** duración gestionada por Identity. `LoginPath = "/Account/Login"`, `AccessDeniedPath = "/Account/AccessDenied"`.
- **Bloqueo:** Identity puede bloquear cuentas por intentos fallidos si `LockoutEnabled = true`.

### 6.2 Autenticación del ciudadano

La autenticación del ciudadano es **independiente de Identity**:

1. El ciudadano ingresa su DNI en `/Inscripcion`.
2. Se genera un código OTP de 6 dígitos. El código se envía mediante `INotificador` (en producción: SMS/WhatsApp; en desarrollo: visible en pantalla).
3. Se crea una `SesionCiudadana` que almacena el hash HMACSHA256 del OTP (no el código en texto plano).
4. El ciudadano ingresa el código → el servicio verifica el hash, controla intentos fallidos.
5. Si la verificación es correcta, se establece una cookie HttpOnly con el `Token` UUID de la sesión (vida: `Sesion:VidaMinutos` = 30 min configurable).
6. Las acciones del portal ciudadano verifican esta cookie en cada request.

### 6.3 Autorización por roles

| Rol | Constante en código | Acceso |
|---|---|---|
| `PersonalSubGerencia` | `IdentityRoles.PersonalSubGerencia` | Acceso total a panel municipal, solicitudes digitales, comités, dirigentes, importación |
| `DirigenteComite` | `IdentityRoles.DirigenteComite` | Gestión de su comité, registro offline, reporte de cobertura de su comité |

**Política `ComiteAccess`:** aplicada en la API REST. `ComiteAccessHandler` verifica que el usuario sea `PersonalSubGerencia` o que sea `DirigenteComite` con `ComiteId` coincidente con el recurso solicitado.

### 6.4 Protección del ciclo OTP

| Parámetro | Valor configurable | Descripción |
|---|---|---|
| `Otp:VidaMinutos` | 10 | El código OTP expira a los 10 minutos |
| `Otp:MaxIntentosFallidos` | 5 | Tras 5 intentos, `SesionCiudadana.Invalidada = true` |
| `Otp:LongitudCodigo` | 6 | Código de 6 dígitos |
| `Otp:ClaveSecreta` | placeholder | Clave HMAC — debe reemplazarse con variable de entorno en producción |
| `Sesion:VidaMinutos` | 30 | Vida de la cookie de sesión tras verificación exitosa |

**El OTP es de un solo uso:** se invalida inmediatamente tras la primera verificación correcta.  
**El control de intentos se persiste en base de datos:** sobrevive reinicios del servidor.  
**La clave HMAC no se persiste en base de datos ni en el repositorio** (solo en configuración).

### 6.5 Protección contra enumeración de DNI

El endpoint de ingreso de DNI devuelve siempre la misma respuesta independientemente de si el DNI existe en el padrón o si tiene teléfono registrado. Esto impide usar el portal como oráculo para identificar beneficiarios activos por DNI.

### 6.6 Protección de documentos privados

- Todos los documentos se almacenan fuera de `wwwroot` bajo la ruta `Documentos:RutaBase` (default en desarrollo: `C:\ProgramaSocialDocs\`).
- Los nombres de archivo en disco son UUID generados por el sistema; el nombre original se conserva solo en la base de datos.
- **Descarga ciudadana** (`/Inscripcion/DescargarDocumentoCiudadano/{id}`): verifica que el DNI de la sesión ciudadana activa coincida con el de la solicitud. Si no hay sesión activa o el DNI no coincide → `NotFound` / redirect.
- **Descarga municipal** (`/Solicitudes/DescargarDocumento/{id}`): verifica que el usuario autenticado tenga alcance sobre el comité de la solicitud (via `PuedeVerSolicitud`).

### 6.7 Protección CSRF

Todos los formularios POST en `InscripcionController` y `SolicitudesController` tienen el atributo `[ValidateAntiForgeryToken]`. Las vistas Razor generan automáticamente el token antifalsificación mediante el helper `asp-antiforgery`.

### 6.8 Configuración de secretos

| Secreto | Ubicación actual | Estado | Acción requerida en producción |
|---|---|---|---|
| `Otp:ClaveSecreta` | `appsettings.json` como placeholder | ⚠️ Pendiente | Mover a variable de entorno o Azure Key Vault |
| `ConnectionStrings:DefaultConnection` | `appsettings.Development.json` | ✅ Solo en desarrollo | Configurar como variable de entorno en producción |
| Contraseñas de usuarios demo | Solo en seeder (`DevelopmentDataSeeder`) | ✅ Solo en desarrollo | No disponibles en producción |

> **Verificado:** `dotnet list package --vulnerable --include-transitive` → **0 vulnerabilidades** en paquetes NuGet.

### 6.9 Vulnerabilidades corregidas en Fase 3

| ID | Vulnerabilidad | Corrección aplicada |
|---|---|---|
| 7.1 | OTP visible en producción | `TempData["OtpDevMode"]` solo se asigna dentro de `if (env.IsDevelopment())` |
| 7.3 | IDOR en descarga de documentos | Verificación de DNI de sesión (ciudadano) y de alcance de comité (municipal) |
| 7.4 | Enumeración de DNI en portal | Respuesta uniforme; sin `LogWarning` que revele si el DNI existe |
| 7.7 | Sin límite de tamaño de archivo en controller | Validación de 5 MB antes de llamar al servicio; mensaje de error explícito |

---

## CAPÍTULO VII. PRUEBAS Y RESULTADOS

### 7.1 Suites de prueba

| Suite | Archivo | Pruebas | Estado |
|---|---|---|---|
| Servicios de dominio principales | `DomainServicesTests.cs` | ~30 | Incluidas en 76/76 total |
| Controladores de cuenta y filtros | `AccountControllerTests.cs` | ~15 | Incluidas en 76/76 total |
| API REST de beneficiarios | `BeneficiariosApiTests.cs` | ~10 | Incluidas en 76/76 total |
| Vistas de creación de beneficiario | `BeneficiarioCreateViewTests.cs` | ~5 | Incluidas en 76/76 total |
| Controlador de inicio público | `HomeControllerTests.cs` | ~3 | Incluidas en 76/76 total |
| Recursos PWA | `PwaResourceTests.cs` | ~3 | Incluidas en 76/76 total |
| Módulo InscripcionDigital (flujo principal) | `InscripcionDigitalTests.cs` | 7 | 7/7 ✅ |
| Subsanación, documentos y revalidación digital | `InscripcionDigitalSubsanacionTests.cs` | 6 | 6/6 ✅ |
| Seguridad del módulo InscripcionDigital | `InscripcionDigitalSeguridadTests.cs` | 5 | 5/5 ✅ |
| **TOTAL** | | **76** | **76/76 ✅** |

> Resultado verificado en `docs/CHECKLIST_DEMOSTRACION.md`: "76/76 pruebas aprobadas".  
> Ejecución directa de los tests de Inscripción + Seguridad durante esta sesión: **11/11 aprobadas**.

### 7.2 Cobertura por funcionalidad

| Funcionalidad | Pruebas que la cubren | Resultado |
|---|---|---|
| Unit of Work y transacciones | `UnitOfWork_CommitsRepositoryChangesInTransaction` | ✅ |
| Índice único de DNI activo | `BeneficiarioIndex_AllowsInactiveDniButRejectsSecondActiveRecord` | ✅ |
| Nombre de comité único | `Comite_RejectsDuplicateName` | ✅ |
| Creación de cuenta de dirigente | `DirigenteCreation_AssignsSelectedCommitteeAndRequiresPasswordChange` | ✅ |
| Sesión OTP: verificación correcta | `SesionCiudadana_VerificacionCorrecta_MarcaVerificada` | ✅ |
| OTP de un solo uso | `SesionCiudadana_TokenUsadoDosVeces_FallaSegundaVez` | ✅ |
| Bloqueo por intentos fallidos | `SesionCiudadana_IntentosFallidos_BloqueoAlMaximo` | ✅ |
| Presentar inscripción | `Inscripcion_PresentarValida_CreaEntradaYBitacora` | ✅ |
| Aprobar inscripción → padrón | `Inscripcion_Aprobar_CreaBeneficiario` | ✅ |
| Observar inscripción | `Inscripcion_Observar_CambiaEstado` | ✅ |
| Rechazar inscripción | `Inscripcion_Rechazar_CambiaEstado` | ✅ |
| Índice único DNI activo en solicitud | `Inscripcion_DniDuplicadoActivo_Rechaza` | ✅ |
| Subsanación de inscripción | `Subsanacion_FlujoCompleto_ObservadaASubsanada` | ✅ |
| Subsanación sin autorización (DNI incorrecto) | `Subsanacion_SinTokenCorrecto_Rechaza` | ✅ |
| Cambio de estado de documento | `Documento_CambioEstadoSoloDesdeCargado` | ✅ |
| Documento con magic numbers inválidos | `Documento_MagicNumbersArchivoInvalido_Rechaza` | ✅ |
| Documento PDF válido guardado | `Documento_PdfValido_SeGuardaYEsDescargable` | ✅ |
| Subsanación de revalidación | `RevalidacionSubsanacion_FlujoCompleto` | ✅ |
| IDOR: subsanación con DNI incorrecto | `Subsanacion_ConDniIncorrecto_Rechaza` | ✅ |
| PNG válido (magic number) | `Documento_PngValido_MagicNumber_SeAcepta` | ✅ |
| EXE disfrazado de PNG rechazado | `Documento_PngConCabeceraExe_Rechaza` | ✅ |
| Límite máximo de documentos | `Documento_SuperaLimiteMaxPorSolicitud_Rechaza` | ✅ |
| Reemplazo no cuenta contra el límite | `Documento_ReemplazarNoContaContraLimite` | ✅ |

### 7.3 Pruebas de seguridad

Las 5 pruebas de `InscripcionDigitalSeguridadTests.cs` cubren los escenarios de seguridad críticos del módulo de Inscripción Digital:

1. **`Subsanacion_ConDniIncorrecto_Rechaza`:** un ciudadano con DNI `99999999` no puede subsanar una solicitud que pertenece a DNI `12121212`. El servicio devuelve `Exito = false` con mensaje que contiene "permisos". La solicitud permanece en estado `Observada`.

2. **`Documento_PngValido_MagicNumber_SeAcepta`:** un archivo con magic number PNG (`89 50 4E 47 0D 0A 1A 0A`) es aceptado. El tipo de contenido detectado es `image/png`. El nombre en disco es UUID (no revela el nombre original `foto.png`).

3. **`Documento_PngConCabeceraExe_Rechaza`:** un archivo con extensión `.png` pero con cabecera EXE (`4D 5A 90 00`) lanza `InvalidOperationException`. El archivo no se persiste.

4. **`Documento_SuperaLimiteMaxPorSolicitud_Rechaza`:** tras subir 3 documentos (límite configurado), el 4.° lanza `InvalidOperationException` con mensaje que menciona el límite (`3`).

5. **`Documento_ReemplazarNoContaContraLimite`:** reemplazar un documento rechazado no bloquea la operación aunque ya haya 3 documentos activos. El nuevo documento tiene `DocumentoReemplazadoId` correcto y estado `Cargado`.

### 7.4 Errores detectados y corregidos

| Fase | Error | Corrección |
|---|---|---|
| Fase 3 | OTP visible en producción | Guard `IsDevelopment()` en bloque `TempData["OtpDevMode"]` |
| Fase 3 | IDOR en descarga de documentos | Verificación de DNI de sesión (ciudadano) y alcance (municipal) |
| Fase 3 | Sin validación de tamaño en controlador | Validación previa de 5 MB con mensaje de error |
| Fase 3 | Enumeración de DNI posible | Respuesta uniforme en `IngresarDni` |
| Fase 3 | `LimpiarSesionesExpiradasAsync` cargaba todas las filas | Reemplazado con `ExecuteDeleteAsync` |
| Fase 3 | Panel Rechazar no visible para estado Observada | Variable `estaObservada` en `DetalleInscripcion` y `DetalleRevalidacion` |

---

## CAPÍTULO VIII. LIMITACIONES Y PENDIENTES

| ID | Tipo | Descripción | Impacto | Decisión requerida |
|---|---|---|---|---|
| L-01 | Funcional | OTP en desarrollo visible en pantalla. En producción no llega por SMS/WhatsApp (requiere implementar `INotificador` real). | Bloquea el uso por ciudadanos reales | Seleccionar e integrar proveedor SMS/WhatsApp |
| L-02 | Funcional | Revalidación para demo requiere botón "Simular vencimiento". Beneficiarios del seeder se crean con fecha reciente. | Solo para demostración | No aplica en producción |
| L-03 | Base de datos | `SesionCiudadanaToken` en entidades de solicitud ya no se usa para autorización activa. Campo de trazabilidad. | Deuda técnica menor | CF-07: confirmar si se necesita para auditorías históricas |
| L-04 | Negocio | Si una solicitud de inscripción se aprueba sin comité asignado, la aprobación falla con mensaje claro. El ciudadano debe ser observado para corregirlo. | Requiere intervención del personal | CF-04: ¿es obligatorio el comité en la inscripción? |
| L-05 | Producción | `Otp:ClaveSecreta` en `appsettings.json` es placeholder. Debe moverse a variable de entorno o Key Vault. | Riesgo de seguridad en producción | PROD-01: configurar antes del despliegue |
| L-06 | Producción | `Documentos:RutaBase` vacío en producción activa fallback a `Path.GetTempPath()`. | Pérdida de documentos en reinicios | PROD-02: configurar ruta protegida |
| L-07 | Producción | Cookie de sesión con `Secure = Request.IsHttps` (condicional). En producción debe ser siempre `true`. | Riesgo si se usa HTTP | PROD-03: forzar HTTPS + cookie secure |
| L-08 | Funcional | Política de retención de documentos de solicitudes resueltas no definida. | Crecimiento indefinido del almacenamiento | CF-06: definir periodo de retención |
| L-09 | Integración | No integra con RENIEC ni SISFOH para validación de identidad en tiempo real. | Decisión de diseño — ver `design.md` | No aplica en versión actual |
| L-10 | Integración | `INotificador` está registrado como `NotificadorSimulado`. Las notificaciones de revalidación no llegan a beneficiarios reales. | Funcionalidad pendiente | Integrar proveedor real de mensajería |
| L-11 | Negocio | CF-02: ¿se acepta solicitud de revalidación antes de que venza el período? | Regla de negocio no confirmada | Confirmar con área municipal |
| L-12 | Negocio | CF-03: ¿qué campos puede proponer actualizar el ciudadano en la revalidación? | Funcionalidad parcialmente implementada | Confirmar con área municipal |

---

## CAPÍTULO IX. GUÍA DE INSTALACIÓN Y EJECUCIÓN

### 9.1 Requisitos

| Herramienta | Versión mínima | Verificación |
|---|---|---|
| .NET SDK | 10.0 | `dotnet --version` debe mostrar 10.x |
| SQL Server LocalDB | 2019 / 2022 | Incluido con Visual Studio o instalable por separado |
| Navegador web | Cualquier moderno | Chrome, Edge, Firefox |

### 9.2 Configuración inicial

La aplicación usa `appsettings.Development.json` automáticamente en modo desarrollo. La cadena de conexión apunta a:

```
Server=(localdb)\MSSQLLocalDB;Database=Proyecto;Trusted_Connection=True;
MultipleActiveResultSets=true;TrustServerCertificate=True;
Max Pool Size=200;Min Pool Size=10
```

**Ruta de documentos adjuntos:** `C:\ProgramaSocialDocs\` (se crea automáticamente al subir el primer documento).

**Clave OTP:** en modo desarrollo usa el placeholder de `appsettings.json`. En producción debe reemplazarse con variable de entorno.

### 9.3 Comandos de instalación

```powershell
# Desde la raíz del repositorio
cd "c:\Programa Social\Proyecto"
dotnet restore
dotnet build
```

### 9.4 Migraciones

Las migraciones se aplican automáticamente al arrancar la aplicación (vía `EnsureCreatedAsync` en los seeders y `Database.Migrate()` si está configurado). Para aplicarlas manualmente:

```powershell
cd "c:\Programa Social\Proyecto"
dotnet ef database update
```

Para verificar las migraciones aplicadas:

```powershell
dotnet ef migrations list
```

Resultado esperado (7 migraciones, `ModuloInscripcionDigital` como última):
```
20261127123241_InitialCreate
20261128203249_GestionComitesYDirigentes
20261129041915_AlertasDuplicados
20261129105025_RevalidacionYNotificaciones
20261129113142_PwaRegistroOfflineIdempotente
20261129134824_ImportacionStaging
20261203210315_ModuloInscripcionDigital
```

### 9.5 Ejecución

```powershell
# Verificar LocalDB
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB   # Si no está en ejecución

# Iniciar la aplicación
cd "c:\Programa Social\Proyecto"
dotnet run
```

La aplicación arranca en **http://localhost:5288** (el puerto puede variar según el log de arranque).

> **Primera ejecución:** el seeder crea automáticamente comités, programas, 1 000 beneficiarios ficticios y los datos de demostración del módulo de inscripción digital. Puede tardar hasta 30 segundos.

### 9.6 Usuarios de desarrollo

**Personal municipal (`PersonalSubGerencia`):**

| Campo | Valor |
|---|---|
| Usuario | `personal.prueba` |
| Contraseña | `Personal123!` |
| Acceso | Todos los módulos |

**Dirigentes de comité (`DirigenteComite`):**

| Usuario | Contraseña | Comité |
|---|---|---|
| `dirigente1` | `Dirigente123!` | Comité 1 |
| `dirigente2` | `Dirigente123!` | Comité 2 |
| `dirigente3` | `Dirigente123!` | Comité 3 |

**Ciudadanos para demo (portal `/Inscripcion`, sin cuenta de usuario — se identifican por DNI + OTP):**

| DNI ficticio | Nombre | Estado de solicitud |
|---|---|---|
| `90000001` | Lucía Quispe Palomino | Inscripción Presentada |
| `90000002` | Rosa Huamán Sulca | Inscripción Observada |
| `90000003` | Carmen Oré Huaytalla | Inscripción Subsanada |
| `90000004` | Julia Ayala Rojas | Inscripción Aprobada → en padrón |
| `90000005` | Elena Cárdenas Yucra | Inscripción Rechazada |
| `90000006` | Ana Pillaca Llamocca | Revalidación Presentada |
| `90000007` | Teresa Pariona Sulca | Revalidación Observada |
| `90000008` | Noemí Chuchón Ochoa | Beneficiaria activa (usar con "Simular vencimiento") |

> DNI ficticios de la serie `90xxxxxx` reservada para pruebas. No corresponden a personas reales.

### 9.7 Solución de problemas

| Problema | Solución |
|---|---|
| `LocalDB` no inicia | `sqllocaldb start MSSQLLocalDB` |
| Error de migración al arrancar | `dotnet ef database update` manualmente |
| Puerto 5288 ocupado | Verificar el log de arranque para el puerto real |
| Documentos no se guardan | Verificar que `C:\ProgramaSocialDocs\` sea accesible o configurar `Documentos:RutaBase` |
| OTP no llega en producción | Implementar `INotificador` real (ver `L-01`) |

---

## CAPÍTULO X. GUÍA DE DEMOSTRACIÓN

> Documento completo en: `c:\Programa Social\docs\GUIA_DEMOSTRACION.md`  
> Checklist de verificación en: `c:\Programa Social\docs\CHECKLIST_DEMOSTRACION.md`

### Inicio rápido

```powershell
# 1. Verificar LocalDB
sqllocaldb start MSSQLLocalDB

# 2. Iniciar la aplicación
cd "c:\Programa Social\Proyecto"
dotnet run

# 3. URLs de acceso
# Portal ciudadano:  http://localhost:5288/Inscripcion
# Panel municipal:   http://localhost:5288/Account/Login
# Swagger API:       http://localhost:5288/swagger (solo en Development)
```

### Resumen de escenarios

| # | Escenario | Actor | DNI / Usuario | Acción | Resultado esperado |
|---|---|---|---|---|---|
| 1 | Nueva inscripción ciudadana | Ciudadano | `90000001` | Ingresar DNI → OTP → Ver solicitud Presentada | Número de seguimiento visible |
| 2 | Observación y subsanación | Ciudadano | `90000002` | Ver solicitud Observada → Subsanar | Estado → Subsanada |
| 3 | Aprobación de inscripción | Personal | `personal.prueba` | Aprobar solicitud de `90000003` | Beneficiario creado en padrón |
| 4 | Observar y rechazar | Personal | `personal.prueba` | Observar/rechazar solicitud de `90000001` | Cambio de estado + bitácora |
| 5 | Evaluación documental | Personal | `personal.prueba` | Aceptar/rechazar documentos adjuntos | Badge de estado por documento |
| 6 | Revalidación digital | Personal + Ciudadano | `90000008` | Simular vencimiento → ciudadano presenta → aprobar | `RevalidacionBeneficiario.Estado = Completa` |
| 7 | Padrón y reportes | Personal | `personal.prueba` | Consultar cobertura → Exportar CSV | Archivo CSV descargado |

---

## CAPÍTULO XI. CONCLUSIONES Y RECOMENDACIONES

### Conclusiones

1. **Arquitectura validada:** el monolito modular ASP.NET Core MVC demostró ser adecuado para el alcance del proyecto. La separación de responsabilidades entre módulos permitió agregar el canal ciudadano de Inscripción Digital sin afectar los módulos existentes.

2. **Integración limpia:** el módulo `InscripcionDigital` reutiliza `BeneficiarioService.RegistrarAsync` y `RevalidacionService.RevalidarAsync` sin duplicar lógica de negocio ni romper las invariantes del padrón.

3. **Seguridad implementada:** los 7 ítems de seguridad de la Fase 3 cubren los vectores de riesgo principales del portal ciudadano: OTP hashado en base de datos, anti-enumeración de DNI, IDOR en documentos, CSRF, y validación por magic numbers.

4. **Pruebas exhaustivas:** 76 pruebas automatizadas que cubren el flujo completo desde la presentación de solicitudes hasta la aprobación, incluyendo casos de seguridad y límites de documentos.

5. **Restricciones de producción claras:** las 3 decisiones pendientes para producción (clave HMAC, ruta de documentos, HTTPS) están documentadas y delimitadas.

### Recomendaciones

1. **Producción inmediata (antes del despliegue):**
   - Configurar `Otp:ClaveSecreta` como variable de entorno o Azure Key Vault (ver L-05).
   - Configurar `Documentos:RutaBase` con ruta protegida en el servidor (ver L-06).
   - Forzar HTTPS y cookie `Secure = true` incondicionalmente (ver L-07).

2. **Corto plazo:**
   - Integrar proveedor real de SMS o WhatsApp para OTP y notificaciones (ver L-01, L-10).
   - Confirmar con el área municipal las preguntas CF-01 a CF-07 de `design.md`.
   - Definir política de retención de documentos adjuntos (ver L-08).

3. **Mediano plazo:**
   - Implementar pruebas de carga para validar el rendimiento con el padrón de referencia de 15 000 beneficiarios (ver AC-02).
   - Evaluar la eliminación del campo `SesionCiudadanaToken` en una migración futura (ver L-03, CF-07).
   - Configurar procedimiento de respaldo diario de la base de datos SQL Server (ver AC-09).

4. **Deuda técnica menor:**
   - El campo `SesionCiudadanaToken` en las entidades de solicitud está documentado como sin uso activo para autorización. Puede eliminarse con una migración previo acuerdo con el área municipal.

---

## APÉNDICE A. ESPECIFICACIONES OPENSPEC

### A.1 Especificaciones de módulos existentes (13 specs)

| # | Nombre del spec | Ruta | Módulo implementado |
|---|---|---|---|
| 1 | `authentication` | `openspec/specs/authentication/spec.md` | `Modules/Autenticacion` |
| 2 | `beneficiary-management` | `openspec/specs/beneficiary-management/spec.md` | `Modules/Beneficiarios` |
| 3 | `beneficiary-api` | `openspec/specs/beneficiary-api/spec.md` | `Controllers/BeneficiariosApiController` |
| 4 | `committee-management` | `openspec/specs/committee-management/spec.md` | `Modules/Comites` |
| 5 | `leader-accounts` | `openspec/specs/leader-accounts/spec.md` | `Modules/Autenticacion/Services/DirigenteAccountService` |
| 6 | `duplicate-detection` | `openspec/specs/duplicate-detection/spec.md` | `Modules/Duplicados` |
| 7 | `periodic-revalidation` | `openspec/specs/periodic-revalidation/spec.md` | `Modules/Revalidacion` |
| 8 | `beneficiary-notifications` | `openspec/specs/beneficiary-notifications/spec.md` | `Modules/Notificaciones` |
| 9 | `coverage-reporting` | `openspec/specs/coverage-reporting/spec.md` | `Modules/Reportes` |
| 10 | `historical-data-staging` | `openspec/specs/historical-data-staging/spec.md` | `Modules/Staging` |
| 11 | `offline-beneficiary-registration` | `openspec/specs/offline-beneficiary-registration/spec.md` | `Controllers/OfflineController` + PWA |
| 12 | `public-home` | `openspec/specs/public-home/spec.md` | `Controllers/HomeController` |
| 13 | `role-based-access` | `openspec/specs/role-based-access/spec.md` | `Modules/Autenticacion` (roles + handlers) |

### A.2 Change request: módulo InscripcionDigital

| Artefacto | Ruta |
|---|---|
| Diseño técnico | `openspec/changes/digital-enrollment/design.md` |
| Tareas de implementación | `openspec/changes/digital-enrollment/tasks.md` |

**Estado del change request:** completado (Fases 2, 3 y 4). Todas las tareas marcadas `[x]`.

### A.3 Cambio archivado

| Nombre | Ruta |
|---|---|
| `2026-11-27-consolidate-system-requirements` | `openspec/changes/archive/2026-11-27-consolidate-system-requirements/` |

---

## APÉNDICE B. ESTRUCTURA DE ARCHIVOS CLAVE

| Archivo | Propósito |
|---|---|
| `Proyecto/Program.cs` | Composición del contenedor DI, pipeline HTTP, seeders, Swagger |
| `Proyecto/Data/AppDbContext.cs` | DbContext central con Fluent API, índices y restricciones |
| `Proyecto/Data/Migrations/` | 7 migraciones EF Core (historial completo del esquema) |
| `Proyecto/Modules/Autenticacion/IdentityRoles.cs` | Constantes de roles del sistema |
| `Proyecto/Modules/InscripcionDigital/Data/DemoSeeder.cs` | Datos de demostración para 8 escenarios ciudadanos |
| `Proyecto/Modules/Beneficiarios/Data/DevelopmentDataSeeder.cs` | 1 000 beneficiarios ficticios para desarrollo |
| `Proyecto/Shared/Auditoria/AuditoriaService.cs` | Servicio transversal de auditoría |
| `Proyecto/appsettings.json` | Configuración base (OTP, sesión, documentos, revalidación, notificaciones) |
| `Proyecto/appsettings.Development.json` | Cadena de conexión LocalDB + parámetros de desarrollo |
| `openspec/config.yaml` | Restricciones del stack tecnológico |
| `openspec/changes/digital-enrollment/design.md` | Decisiones arquitectónicas del módulo InscripcionDigital (11 decisiones) |
| `docs/GUIA_DEMOSTRACION.md` | Guía completa de demostración con 7 escenarios |
| `docs/CHECKLIST_DEMOSTRACION.md` | 50+ ítems verificables de la demo |
| `analisis-de-sistema/03-requisitos-funcionales.md` | RF-01 a RF-14 (+ RF-15/RF-16 implícitos en digital-enrollment) |
| `analisis-de-sistema/04-atributos-de-calidad.md` | AC-01 a AC-09 |
| `arquitectura/enfoque-arquitectonico.md` | Justificación del monolito modular MVC |
| `arquitectura/C4/` | Diagramas C1-Contexto, C2-Contenedores, C3-Componentes, C4-Código |
| `Proyecto.Tests/` | 9 archivos de pruebas (76 pruebas totales) |
| `coverage/` | Reporte HTML de cobertura de código |

---

## APÉNDICE C. GLOSARIO DE TÉRMINOS TÉCNICOS

| Término | Definición |
|---|---|
| **Monolito modular** | Arquitectura donde toda la aplicación se despliega como un único proceso pero internamente está organizada en módulos con responsabilidades definidas |
| **MVC** | Model-View-Controller: patrón de diseño que separa datos (modelo), presentación (vista) y lógica de control (controlador) |
| **EF Core** | Entity Framework Core: ORM (Object-Relational Mapper) de Microsoft para .NET |
| **ORM** | Object-Relational Mapper: capa de abstracción que convierte objetos .NET en consultas SQL |
| **Unit of Work** | Patrón que agrupa operaciones de base de datos en una única transacción coordinada |
| **Repository** | Patrón que abstrae el acceso a datos detrás de una interfaz, desacoplando la lógica de negocio del motor de base de datos |
| **DI** | Dependency Injection (Inyección de Dependencias): patrón que provee las dependencias de un componente desde fuera, facilitando pruebas y desacoplamiento |
| **Identity** | ASP.NET Core Identity: framework de autenticación y gestión de usuarios incluido en ASP.NET Core |
| **OTP** | One-Time Password: código de uso único generado para autenticar al ciudadano en el portal de inscripción digital |
| **HMACSHA256** | Hash-based Message Authentication Code con SHA-256: algoritmo criptográfico usado para firmar el OTP |
| **IDOR** | Insecure Direct Object Reference: vulnerabilidad que permite acceder a recursos de otros usuarios usando IDs predecibles |
| **CSRF** | Cross-Site Request Forgery: ataque que fuerza a un usuario autenticado a ejecutar acciones no deseadas |
| **Magic numbers** | Bytes iniciales de un archivo que identifican su tipo real, independientemente de la extensión declarada |
| **PWA** | Progressive Web App: aplicación web que usa Service Workers e IndexedDB para funcionar offline |
| **Service Worker** | Script del navegador que intercepta solicitudes de red y permite el funcionamiento offline de la PWA |
| **IndexedDB** | Base de datos del navegador usada por la PWA para almacenar registros offline |
| **Idempotencia** | Propiedad de una operación que produce el mismo resultado sin importar cuántas veces se ejecute con los mismos parámetros |
| **Padrón** | Registro oficial de beneficiarios activos de los programas sociales |
| **Staging** | Área de preparación para validar datos históricos antes de incorporarlos al padrón principal |
| **Bitácora** | Registro cronológico de los cambios de estado de cada solicitud de inscripción o revalidación digital |
| **Revalidación** | Proceso periódico (cada 6 meses) para verificar que un beneficiario sigue cumpliendo los requisitos del programa |
| **DNI** | Documento Nacional de Identidad (Perú): identificador único de 8 dígitos numéricos |
| **Comité** | Organización de base que agrupa a beneficiarios de un mismo sector o programa social |
| **DirigenteComite** | Rol del sistema: responsable de un comité, con acceso restringido a su propio comité |
| **PersonalSubGerencia** | Rol del sistema: personal municipal con acceso total a todos los módulos |
| **LocalDB** | Versión ligera de SQL Server para desarrollo, incluida con Visual Studio |
| **Swagger / OpenAPI** | Especificación estándar para documentar y explorar APIs REST interactivamente |
| **Coverlet** | Herramienta de cobertura de código para proyectos .NET |
| **xUnit** | Framework de pruebas unitarias para .NET |
| **IMemoryCache** | Interfaz de ASP.NET Core para caché en memoria del proceso |
| **Vaso de Leche** | Programa social peruano que distribuye alimentos a niños y madres gestantes |
| **Comedores Populares** | Programa social peruano que provee raciones alimentarias a bajo costo |
| **CF-xx** | Confirmación Funcional pendiente: decisión de negocio que requiere aprobación del área municipal |
| **PROD-xx** | Pendiente de producción: configuración que debe hacerse antes del despliegue productivo |

---

*Fin del documento*

---

**Generado:** 2026-12-03  
**Basado exclusivamente en:** código fuente, especificaciones y documentación del repositorio `c:\Programa Social`  
**Secretos expuestos:** ninguno — las contraseñas de demostración son ficticias para entorno Development únicamente
