# Mejoras propuestas para el análisis del sistema

El Sistema de Gestión de Programas Sociales de Huamanga cuenta con una primera versión funcional y una ejecución documentada de **44 pruebas aprobadas el 30 de noviembre de 2026**. Esa ejecución aporta evidencia sobre los casos de la suite. Cada criterio de aceptación requiere su propia evidencia para determinar si quedó validado. Las acciones de este documento son propuestas para una revisión futura. [Línea base de verificación](../../analisis-de-sistema/08-medicion-de-calidad.md#9-línea-base-de-verificación-ejecutada)

## 1. Unificar el catálogo de requisitos

Definir cuál documento será la referencia oficial de identificadores. Después, alinear los requisitos detallados, las historias de usuario, los actores y las referencias de las especificaciones. Durante la revisión puede usarse una tabla de equivalencias para apurar la corrección de referencias sin perder su significado.

| Código | En `requerimientos.md` | En `03-requisitos-funcionales.md` |
|---|---|---|
| RF-03 | Inactivación de beneficiarios | Actualización de beneficiarios |
| RF-04 | Alerta al personal municipal por posible duplicado | Desactivación de beneficiarios |
| RF-10 | Exportación del padrón y reportes | Importación de información histórica |

Revisar también las restricciones técnicas. El consolidado indica **.NET 10 y EF Core 10**, en línea con el proyecto, mientras que los documentos detallados todavía mencionan versiones 9. [Requisitos consolidados](../../analisis-de-sistema/requerimientos.md) · [Requisitos funcionales](../../analisis-de-sistema/03-requisitos-funcionales.md) · [Restricciones](../../analisis-de-sistema/05-restricciones.md) · [Proyecto.csproj](../../Proyecto/Proyecto.csproj)

## 2. Aclarar los permisos por rol y comité

Agregar una matriz con una fila por operación y columnas para **rol**, **alcance del comité** y **resultado esperado**. Empezar por registrar, editar, inactivar y consultar el historial de beneficiarios. Incluir también la resolución de alertas, la gestión de comités y dirigentes, la aprobación de importaciones y el acceso a reportes.

El documento detallado identifica al personal municipal como actor principal de la inactivación. El consolidado también describe esa tarea para el dirigente y el controlador admite ambos roles con el alcance correspondiente. Conviene dejar explícito si el dirigente puede inactivar beneficiarios de su comité y en qué condiciones. El código registra `DirigenteComite` y `PersonalSubGerencia`. El análisis debe aclarar si el administrador se contempla como rol de la primera versión o como actor previsto. [Actores](../../analisis-de-sistema/01-actores.md) · [Requisitos funcionales](../../analisis-de-sistema/03-requisitos-funcionales.md) · [Controlador de beneficiarios](../../Proyecto/Controllers/BeneficiariosController.cs) · [Roles registrados](../../Proyecto/Modules/Autenticacion/RoleSeeder.cs)

## 3. Vincular cada criterio con su prueba y resultado

Ampliar la trazabilidad actual de historias y requisitos con una fila por criterio verificable. Usar estados como **validado**, **parcial**, **pendiente de evidencia** o **fuera del alcance acordado**. Mantener el detalle de versión, entorno y fecha junto a la evidencia de ejecución.

| Historia | Criterio de aceptación | Prueba o evidencia | Resultado y estado |
|---|---|---|---|
| HU-02 | Un DNI con una inscripción activa se rechaza y se registra una alerta. | `BeneficiarioService_RejectsActiveDuplicateAndAuditsSuccessfulRegistration` | Cubierto a nivel de servicio en la suite documentada. |
| HU-11 | Un alta guardada sin conexión se sincroniza al volver la red y aparece una sola vez en el padrón. | Pruebas de la API y evidencia pendiente de un recorrido completo en navegador. | Parcial. La API cubre el reenvío idempotente. |

Añadir el identificador oficial del requisito a cada fila cuando se resuelva la numeración. [Trazabilidad actual](../../analisis-de-sistema/02-historias-de-usuario.md) · [Pruebas de servicios y altas offline](../../Proyecto.Tests/DomainServicesTests.cs) · [Validación PWA](../../docs/pwa.md)

### Casos que conviene documentar o ampliar

| Área | Evidencia disponible | Mejora propuesta |
|---|---|---|
| Beneficiarios y auditoría | Casos de alta, edición, inactivación con motivo, duplicados y persistencia del historial. | Registrar pruebas de punta a punta para rechazar una inactivación sin motivo, mostrar el historial autorizado y restringir el historial de otro comité. [Escenarios de beneficiarios](../../openspec/specs/beneficiary-management/spec.md) |
| Roles y comités | Casos de inicio de sesión, listado limitado al comité y autorización por rol. | Usar la matriz de permisos para registrar, por cada operación, el resultado esperado para el comité propio, otro comité y un usuario sin sesión. [Pruebas de cuentas](../../Proyecto.Tests/AccountControllerTests.cs) · [Pruebas de la API](../../Proyecto.Tests/BeneficiariosApiTests.cs) |
| Importación histórica | Casos de CSV inválido, DNI repetido, aprobación repetida, límite de 500 filas válidas y reversión del lote ante un conflicto. | Trasladar los límites y resultados esperados a los criterios de aceptación. Registrar el recorrido desde la carga del CSV hasta la consulta de las filas incorporadas al padrón. [Especificación de importación](../../openspec/specs/historical-data-staging/spec.md) · [Pruebas de servicios](../../Proyecto.Tests/DomainServicesTests.cs) |
| Registro sin conexión | Pruebas de entrega de recursos PWA e idempotencia del alta en la API. | Registrar en navegador la desconexión, el alta local, la recarga, la reconexión y la sincronización. Incluir sesión expirada y DNI duplicado al sincronizar. [Especificación offline](../../openspec/specs/offline-beneficiary-registration/spec.md) · [Validación PWA](../../docs/pwa.md) |
| Reportes y notificaciones | Cobertura por comité y programa, exportación CSV y pruebas de notificaciones con envío simulado y reintentos. | Indicar que el mapa geográfico, Excel/PDF y la entrega real por SMS o WhatsApp quedan pendientes de definición o validación según el alcance acordado. [Exportación CSV](../../Proyecto/Controllers/ReportesController.cs) · [Notificador simulado](../../Proyecto/Modules/Notificaciones/Services/NotificadorSimulado.cs) |

## 4. Actualizar la validación de atributos de calidad

El plan de medición cita `DuplicateDetection_WithConfiguredBeneficiaryCount_UsesIndexAndCache`. La prueba actual, `DuplicateDetection_DoesNotCacheDniLookups`, comprueba que una consulta refleje un alta realizada después de la primera búsqueda. Conviene actualizar esa referencia y registrar la medición de rendimiento como pendiente. Las corridas de lectura de la API con k6 pueden conservarse como evidencia de ese escenario local. El criterio de detección de duplicados requiere medir la operación correspondiente. [Plan de medición](../../analisis-de-sistema/08-medicion-de-calidad.md) · [Prueba actual](../../Proyecto.Tests/DomainServicesTests.cs) · [Resultados de rendimiento](../../docs/rendimiento.md)

| Atributo | Evidencia que conviene añadir |
|---|---|
| Rendimiento y capacidad | Medir la validación de duplicados con el padrón de referencia de **15 000 beneficiarios**. Documentar concurrencia, entorno y latencias, y comparar con el criterio de **menos de 500 ms**. Si se adopta el p95 como criterio de aceptación, dejarlo acordado antes de medir. |
| Disponibilidad | Registrar interrupciones y mantenimiento durante el periodo de observación y calcular el resultado frente al objetivo mensual del **99 %**. |
| Usabilidad y compatibilidad | Definir tareas y umbrales con usuarios representativos. Registrar éxito, errores y tiempos. Documentar los navegadores y dispositivos probados, incluido el flujo offline. |
| Seguridad y auditoría | Identificar los controles y eventos obligatorios. Registrar resultados de permisos y comprobar que cada evento auditable conserve los campos exigidos. La evidencia actual es parcial. |
| Mantenibilidad | Revisar responsabilidades y dependencias de módulos con una lista de criterios acordada. Registrar el impacto de un cambio representativo. |
| Respaldo y recuperación | Registrar una restauración de prueba, verificar la integridad de los datos recuperados y documentar el tiempo de recuperación. |

Para cada resultado se propone guardar **criterio, fecha, versión, entorno, datos, procedimiento, resultado y archivo de evidencia**. [Requisitos no funcionales](../../analisis-de-sistema/07-requisitos-no-funcionales.md) · [Registro de resultados](../../analisis-de-sistema/08-medicion-de-calidad.md#6-registro-de-resultados)

## Orden sugerido

1. Acordar el catálogo oficial y los permisos por rol y comité.
2. Completar la trazabilidad con los casos existentes y distinguir el alcance de la primera versión.
3. Actualizar las referencias del plan de calidad y registrar la evidencia de las evaluaciones pendientes.
