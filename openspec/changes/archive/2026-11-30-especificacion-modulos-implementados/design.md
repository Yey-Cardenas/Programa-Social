# Diseño

## Contexto

Este artefacto describe el estado presente del repositorio para las trece capacidades de los deltas. No propone reestructurar la aplicación. La motivación y el alcance están en [proposal.md](./proposal.md); los contratos observados están en `specs/<capacidad>/spec.md`.

El proyecto respeta la decisión de `arquitectura/`: monolito modular ASP.NET Core MVC sobre .NET 10, EF Core 10 y SQL Server, con Identity, `IMemoryCache` y pruebas xUnit. `Program.cs` registra controladores MVC, políticas de autorización, servicios y el `UnitOfWork`. Hay módulos que usan `IUnitOfWork`/`Repository<TEntity>` y otros que consultan `AppDbContext` directamente; esta documentación no afirma que la arquitectura sea uniforme.

## Objetivos / No objetivos

**Objetivos:**
- Dejar registradas las decisiones técnicas que se observan en código y configuración.
- Vincular patrones y principios SOLID solo con clases e interfaces existentes.
- Hacer visibles los índices, la caché y las limitaciones sin presentarlos como capacidades más amplias que las implementadas.

**No objetivos:**
- Cambiar la arquitectura, reemplazar accesos directos a EF Core ni añadir nuevos índices o políticas de caché.
- Afirmar integraciones externas, pruebas de navegador o umbrales de configuración que no estén en el repositorio.
- Proponer código nuevo como si ya existiera.

## Decisiones

### 1. Gestión de beneficiarios

- **Decisión y patrón:** el controlador MVC delega las operaciones de dominio en `IBeneficiarioService`; `BeneficiarioService` usa `IUnitOfWork` y `Repository<Beneficiario>`, transacciones serializables y `IAuditoriaService`. Se conservan las respuestas y validaciones actuales.
- **SOLID comprobable:** inversión de dependencias (DIP) entre [`BeneficiarioService`](../../../Proyecto/Modules/Beneficiarios/Services/BeneficiarioService.cs) y las interfaces `IBeneficiarioService`, `IUnitOfWork` e `IAuditoriaService`; separación de responsabilidades (SRP) entre controlador, servicio y auditoría en [`BeneficiariosController`](../../../Proyecto/Controllers/BeneficiariosController.cs) y [`AuditoriaService`](../../../Proyecto/Shared/Auditoria/AuditoriaService.cs).
- **Índices y caché:** índice único filtrado de DNI activo en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). El servicio invalida la clave `beneficiario:dni:<DNI>` tras altas, modificaciones e inactivaciones cuando recibe `IMemoryCache`.
- **Alternativas no usadas:** no se usa el controlador para ejecutar directamente todas las reglas de dominio; tampoco se usa borrado físico para la inactivación.
- **Limitaciones:** el servicio acepta `IMemoryCache` opcional y no todos los módulos pasan por él; el motivo vacío al actualizar/inactivar produce `false`.

### 2. Detección de duplicados

- **Decisión y patrón:** `IDuplicateDetectionService` aísla la consulta de DNI activo y mantiene la regla en `DuplicateDetectionService`; las alertas se gestionan por separado mediante `IAlertasDuplicadosService`.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre detección y gestión de alertas en [`DuplicateDetectionService`](../../../Proyecto/Modules/Duplicados/Services/DuplicateDetectionService.cs) y [`AlertasDuplicadosService`](../../../Proyecto/Modules/Duplicados/Services/AlertasDuplicadosService.cs); inversión de dependencias (DIP) mediante `IDuplicateDetectionService`.
- **Índices y caché:** reutiliza el índice único filtrado de DNI activo y el índice de alertas `{Estado, CreadaUtc}` de [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). `IMemoryCache` almacena el resultado durante 30 segundos. Las escrituras de beneficiarios eliminan claves de caché asociadas al DNI.
- **Alternativas no usadas:** no se usa una tabla de duplicados como fuente de verdad para determinar si hay una inscripción activa; la alerta es un registro de incidencia, separado de esa consulta.
- **Limitaciones:** la caché es local al proceso y puede devolver temporalmente el resultado anterior hasta expirar o invalidarse.

### 3. Acceso por roles y comité

- **Decisión y patrón:** autorización mediante roles de Identity, la política `ComiteAccess` y el requisito/handler `ComiteAccessRequirement`/`ComiteAccessHandler`; controladores aplican el rol y ámbito de comité a sus consultas.
- **SOLID comprobable:** separación de responsabilidades (SRP) al extraer la regla en [`ComiteAccessHandler`](../../../Proyecto/Modules/Autenticacion/ComiteAccessHandler.cs), que implementa `IAuthorizationHandler`; inversión de dependencias (DIP) mediante la composición de política y handler en `Program.cs`.
- **Índices y caché:** [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs) no declara un índice específico para autorización por comité ni una caché de permisos. Se apoyan relaciones/consultas EF Core existentes y el comité vinculado al usuario.
- **Alternativas no usadas:** no se implementa una matriz de permisos en memoria como sustituto del handler de autorización.
- **Limitaciones:** algunas acciones limitan el ámbito en el controlador o el servicio, además de la política; la cobertura de pruebas es de política/handler y de controladores concretos, no una prueba exhaustiva de cada ruta.

### 4. Revalidación periódica

- **Decisión y patrón:** `RevalidacionService` calcula pendientes usando la fecha de alta o el último resultado, con meses y días de gracia configurables; un servicio hospedado procesa la periodicidad.
- **SOLID comprobable:** inversión de dependencias (DIP) mediante `IRevalidacionService` e `IBeneficiarioService`; separación de responsabilidades (SRP) entre el dominio y [`RevalidacionBackgroundService`](../../../Proyecto/Modules/Revalidacion/Services/RevalidacionBackgroundService.cs).
- **Índices y caché:** índice único filtrado por `BeneficiarioId` cuando el estado es pendiente en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). No hay caché `IMemoryCache` específica.
- **Alternativas no usadas:** no se mantiene una agenda materializada aparte para decidir vencimientos; el servicio recalcula pendientes desde los datos persistidos.
- **Limitaciones:** la simulación de vencimiento está limitada a 20 beneficiarios por operación; los valores de configuración deben ser positivos y se rechazan con excepción si no lo son.

### 5. Notificaciones a beneficiarios

- **Decisión y patrón:** la cola se procesa desde `NotificacionesService`, que recibe `INotificador`. `NotificadorSimulado` implementa el envío actual; el contrato permite sustituir la estrategia sin acoplar la cola a un proveedor concreto.
- **SOLID comprobable:** inversión de dependencias (DIP) y extensión de estrategia a través de `INotificador` (OCP: se puede registrar otra implementación sin acoplar la cola a ella) en [`NotificacionesService`](../../../Proyecto/Modules/Notificaciones/Services/NotificacionesService.cs), [`INotificador`](../../../Proyecto/Modules/Notificaciones/Interfaces/INotificador.cs) y [`NotificadorSimulado`](../../../Proyecto/Modules/Notificaciones/Services/NotificadorSimulado.cs); el registro concreto está en [`Program.cs`](../../../Proyecto/Program.cs).
- **Índices y caché:** unicidad por `RevalidacionId`, unicidad filtrada de `BeneficiarioActivoId` no nulo e índice `{Estado, CreadaUtc}` en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). No hay `IMemoryCache` específica.
- **Alternativas no usadas:** integración efectiva con SMS o WhatsApp no está registrada; el único adaptador de envío observado es simulado.
- **Limitaciones:** se crean/procesan como máximo 200 notificaciones por ciclo; la política permite tres reintentos además del intento inicial. Los errores se registran y dejan la notificación fallida.

### 6. Reportes de cobertura

- **Decisión y patrón:** `ReportesService` agrega en consultas EF Core por comité y programa y devuelve modelos de reporte; `ReportesController` aplica el ámbito autorizado y presenta o exporta los datos.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre consulta y presentación, e inversión de dependencias (DIP) mediante `IReportesService`; la agregación se concentra en [`ReportesService`](../../../Proyecto/Modules/Reportes/Services/ReportesService.cs).
- **Índices y caché:** no se declaran índices dedicados a las agregaciones ni una caché de reportes en `AppDbContext`/servicio.
- **Alternativas no usadas:** se entrega CSV; no hay exportación Excel/PDF ni mapa geográfico en este módulo.
- **Limitaciones:** las métricas documentadas son agregados por comité/programa y conteo de activos; no se afirma que exista analítica geográfica.

### 7. Staging de datos históricos

- **Decisión y patrón:** `StagingService` separa carga, validación, revisión paginada, aprobación transaccional y descarte. `ImportacionCsvParser` y `ImportacionTexto` concentran parseo y normalización reutilizable.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre parseo CSV y flujo de staging; inversión de dependencias (DIP) mediante `IStagingService`.
- **Índices y caché:** índices `{Estado, FechaCargaUtc}` para lotes y único `{LoteImportacionId, NumeroFila}` para filas en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). Al aprobar, se invalidan claves de caché de DNI de los registros creados.
- **Alternativas no usadas:** la carga no importa directamente cada fila al padrón; utiliza entidades de staging y aprobación explícita. La aprobación usa transacción serializable y valida de nuevo DNI y comité.
- **Limitaciones:** archivo máximo 5 MB y 5.000 filas; máximo 500 filas válidas por lote aprobado; revisión paginada de 50 filas. No existe automatización del proceso de aprobación.

### 8. Registro offline de beneficiarios

- **Decisión y patrón:** el navegador conserva registros en IndexedDB y el service worker sirve los recursos PWA; la sincronización envía altas a la API usando clave idempotente por usuario. El servidor persiste la asociación clave/beneficiario y una huella de contenido.
- **SOLID comprobable:** separación de responsabilidades (SRP) observable entre persistencia/sincronización del cliente en [`site.js`](../../../Proyecto/wwwroot/js/site.js) y la política del service worker en [`sw.js`](../../../Proyecto/wwwroot/sw.js); el endpoint REST recibe el contrato DTO en [`BeneficiariosApiController`](../../../Proyecto/Controllers/BeneficiariosApiController.cs).
- **Índices y caché:** índice único `{UsuarioId, IdLocal}` para idempotencia offline en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs). IndexedDB es almacenamiento del navegador, no `IMemoryCache`. El servidor invalida la caché de DNI al finalizar la importación.
- **Alternativas no usadas:** no se declara una cola server-side como sustituto de la persistencia offline del navegador.
- **Limitaciones:** el cliente procesa hasta 50 registros por ejecución; un `401` conserva la cola y un `409` deja el registro para revisión. No hay prueba xUnit del ciclo real en un navegador; `PwaResourceTests` comprueba recursos/tipos MIME.

### 9. Gestión de comités

- **Decisión y patrón:** MVC en [`ComitesController`](../../../Proyecto/Controllers/ComitesController.cs) consulta y persiste directamente con `AppDbContext`; se validan duplicados tanto antes de guardar como mediante la restricción única de base de datos. No hay servicio de dominio de comités separado en el código inspeccionado.
- **SOLID comprobable:** no se atribuye un principio SOLID verificable a un servicio inexistente; el controlador concentra presentación/validación HTTP y acceso a EF Core, por lo que la separación de responsabilidades es limitada.
- **Índices y caché:** índice único de nombre de comité en [`AppDbContext`](../../../Proyecto/Data/AppDbContext.cs); no se usa `IMemoryCache`.
- **Alternativas no usadas:** no se introduce un `IComiteService`/repositorio específico en este módulo.
- **Limitaciones:** las operaciones están restringidas a `PersonalSubGerencia`; las pruebas xUnit verifican unicidad del nombre y restricción por rol, no todos los flujos de edición/desactivación.

### 10. Cuentas de dirigentes

- **Decisión y patrón:** `DirigenteAccountService` combina Identity (`UserManager`) con EF Core y transacciones para crear dirigente, asignar rol y comité activo, y administrar contraseña temporal/desactivación.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre controlador y [`DirigenteAccountService`](../../../Proyecto/Modules/Autenticacion/Services/DirigenteAccountService.cs); inversión de dependencias (DIP) respecto de operaciones de usuario mediante `UserManager<ApplicationUser>`.
- **Índices y caché:** no se declara un índice adicional de cuenta en `AppDbContext`; Identity y la configuración `RequireUniqueEmail` gestionan las restricciones de identidad. No se usa `IMemoryCache`.
- **Alternativas no usadas:** no se almacena la contraseña temporal en texto plano como contraseña de Identity; se usa `UserManager` para creación y restablecimiento. No se observa un servicio de correo para entregarla.
- **Limitaciones:** la generación temporal es de 12 caracteres y falla explícitamente si la política configurada requiere más. No hay pruebas xUnit encontradas para restablecimiento y desactivación.

### 11. Autenticación

- **Decisión y patrón:** `AccountController` delega autenticación y cambios de contraseña a ASP.NET Core Identity; `AccountStateFilter` comprueba estado activo y cambio obligatorio antes de otras acciones. La sesión usa la cookie configurada en `Program.cs`.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre interacción MVC en [`AccountController`](../../../Proyecto/Controllers/AccountController.cs), filtro de estado en [`AccountStateFilter`](../../../Proyecto/Modules/Autenticacion/Filters/AccountStateFilter.cs) y gestión de credenciales de Identity; inversión de dependencias (DIP) por los gestores de Identity inyectados.
- **Índices y caché:** no hay índices propios del módulo ni `IMemoryCache` específica; Identity administra sus tablas e índices.
- **Alternativas no usadas:** no se observa autenticación JWT ni proveedor externo; la configuración presente es Identity con cookie.
- **Limitaciones:** se activa `lockoutOnFailure`, pero no se fija en `Program.cs` un umbral de cinco intentos. La fixture de pruebas configura tres; por tanto, el bloqueo exacto tras cinco intentos no queda demostrado.

### 12. API de beneficiarios

- **Decisión y patrón:** `BeneficiariosApiController` expone rutas REST con autorización por rol, alcance de comité, DTO con DataAnnotations y delegación de reglas de beneficiario al servicio. Para idempotencia consulta directamente el contexto de datos.
- **SOLID comprobable:** separación de responsabilidades (SRP) entre contrato DTO y entidad; inversión de dependencias (DIP) mediante `IBeneficiarioService` y composición por inyección en [`Program.cs`](../../../Proyecto/Program.cs).
- **Índices y caché:** reutiliza el índice único filtrado de DNI activo y el índice único `{UsuarioId, IdLocal}`. La detección de DNI usa la caché de 30 segundos descrita en la capacidad de duplicados; la API no mantiene caché adicional.
- **Alternativas no usadas:** no se usa un contrato directo de entidad EF como respuesta de la API; el controlador mapea `BeneficiarioDto`.
- **Limitaciones:** el mapeo copia `dto.Id` al modelo, no lo ignora. Las pruebas cubren alta, sesión, duplicado e idempotencia; no se encuentra una suite de integración que pruebe todos los códigos HTTP del contrato.

### 13. Inicio público

- **Decisión y patrón:** `HomeController.Index` detecta visitante anónimo y devuelve un modelo de resumen con totales y desglose nulos antes de consultar reportes o datos del resumen. Para usuarios autenticados aplica alcance de comité a dirigentes.
- **SOLID comprobable:** inversión de dependencias (DIP) para el flujo autenticado mediante `IReportesService`; el comportamiento público está aislado en [`HomeController`](../../../Proyecto/Controllers/HomeController.cs) y comprobado en [`HomeControllerTests`](../../../Proyecto.Tests/HomeControllerTests.cs).
- **Índices y caché:** no se declara un índice o caché de inicio. El flujo anónimo no ejecuta consultas para poblar cifras.
- **Alternativas no usadas:** no se muestra a visitantes un agregado público calculado desde el padrón.
- **Limitaciones:** xUnit valida el modelo devuelto y que el servicio de reportes no sea llamado; no prueba el HTML renderizado en un navegador.

## Riesgos / Compensaciones

- **[Caché local y breve]** Una instancia puede responder con un resultado de DNI cacheado durante hasta 30 segundos → se invalidan claves en los flujos de escritura conocidos; no se afirma consistencia distribuida.
- **[Acceso directo a `AppDbContext` en algunos módulos]** Los patrones no son homogéneos → esta especificación identifica el patrón por módulo y no atribuye repositorio/Unit of Work donde no se usa.
- **[Canal de notificación simulado]** No se envían SMS/WhatsApp reales → se documenta `NotificadorSimulado` como la implementación registrada.
- **[Pruebas incompletas frente a todos los flujos]** Hay comportamiento sin cobertura xUnit o de navegador → queda indicado como limitación, sin convertirlo en aceptación demostrada.
- **[Umbral de bloqueo no fijado en cinco]** El umbral observado en pruebas es tres y no equivale al requisito de cinco → no se especifica ni afirma el valor cinco como comportamiento disponible.

## No implementado

- **`beneficiary-management`:** no hay reactivación automática de beneficiarios inactivos; la dirección es opcional, no obligatoria.
- **`duplicate-detection`:** el sistema no fusiona ni elimina automáticamente beneficiarios; la alerta requiere resolución municipal.
- **`role-based-access`:** no está expuesta la administración general de cualquier tipo de usuario ni la edición de cuentas existentes.
- **`periodic-revalidation`:** la simulación manual de vencimientos solo está disponible para personal municipal en desarrollo y admite hasta 20 beneficiarios; no es una operación de producción.
- **`beneficiary-notifications`:** no hay proveedor SMS/WhatsApp real y no se generan notificaciones de aprobación de inscripción; el ciclo procesa revalidaciones mediante el adaptador simulado.
- **`coverage-reporting`:** no hay mapa, geocodificación, agrupación por zona/distrito ni exportación Excel/PDF; se genera CSV.
- **`historical-data-staging`:** no se admiten Excel ni otros formatos; una fila con errores debe corregirse y cargarse nuevamente, no se incorpora automáticamente.
- **`offline-beneficiary-registration`:** no hay pruebas xUnit que automaticen IndexedDB, pérdida de conectividad ni sincronización en navegador; no se usa Background Sync, la cola se procesa al abrir página, recuperar conexión, volver a primer plano o solicitar sincronización manual.
- **`committee-management`:** no hay operación para eliminar físicamente ni reactivar un comité inactivo.
- **`leader-accounts`:** no se ofrece edición general de datos o reasignación de comité tras la creación; no hay pruebas xUnit del restablecimiento ni la desactivación.
- **`authentication`:** el umbral de cinco intentos fallidos no está configurado ni verificado explícitamente; la fixture xUnit configura tres.
- **`beneficiary-api`:** el `Id` recibido en el DTO se copia al modelo en `POST` y `PUT`; no se ignora. No existe `DELETE`; la baja expuesta es una inactivación por `PATCH`.
- **`public-home`:** xUnit comprueba el modelo anónimo sin cifras y que no se invoquen reportes; no hay prueba de integración del HTML renderizado.

## Plan de migración

No aplica: este cambio solo documenta comportamiento ya existente; no altera esquema, datos ni código ejecutable.

## Preguntas abiertas

No se registran decisiones abiertas. La falta de pruebas o integraciones se deja como limitación verificable, no como una decisión pendiente de diseño.
