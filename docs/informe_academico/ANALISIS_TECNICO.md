# Análisis técnico y diagnóstico

## 1. Funcionalidades existentes

El repositorio contiene implementación para beneficiarios, comités, dirigentes, autenticación, detección de duplicados, staging CSV, revalidación, notificaciones, reportes, registro offline, API REST, portal ciudadano, solicitudes digitales, OTP, documentos, subsanación y bitácora.

## 2. Diagnóstico por hallazgo

| Prioridad | Área | Hallazgo | Evidencia | Acción recomendada |
|---|---|---|---|---|
| Crítica | Configuración Azure | `Otp:ClaveSecreta` está vacío y la aplicación exige 32 bytes fuera de desarrollo | `appsettings.json`, `Program.cs` | Configurar por Key Vault/App Settings y validar el arranque |
| Crítica | Producción | No existe evidencia de despliegue o URL | Búsqueda del repositorio | Obtener y documentar recursos, publicación y comprobaciones |
| Alta | Documentos | La ruta de archivos predeterminada de desarrollo no es portable | `appsettings.Development.json` | Usar almacenamiento persistente y seguro |
| Alta | SMS | El envío real depende de credenciales Telesign no verificadas | `TelesignSmsSender.cs` | Configurar secretos y realizar prueba end-to-end |
| Alta | E2E | Playwright no levantó ni encontró el servidor local | Ejecución realizada | Inicializar la aplicación antes de la prueba |
| Alta | Rendimiento | k6 no fue ejecutado | `docs/rendimiento.md` | Ejecutar cargas aprobadas en entorno controlado |
| Media | Índices | Consulta por DNI puede no aprovechar el índice filtrado actual | `docs/rendimiento.md` | Evaluar índice no filtrado si se confirma el caso operativo |
| Media | Exportación | El reporte puede depender de presentación CSV; PDF/Excel no están documentados como implementados | Código y documentos | Verificar alcance real o implementar exportadores |
| Media | Base de datos | Existen scripts SQL de migración independientes que pueden no corresponder al historial actual | Archivos SQL raíz | Separar scripts de migración EF y verificar que no hayan sido aplicados dos veces |
| Media | Código duplicado | Existen archivos `.backup_*` y `*.backup_*` en el repositorio | Árbol del proyecto | Eliminar o mover fuera del código en una tarea controlada |
| Media | Configuración | Diferencias entre .NET 9 en documentación antigua y .NET 10 en código actual | README y `.csproj` | Actualizar toda documentación inconsistente |
| Media | Seguridad | El uso de cookies, HTTPS y secretos debe confirmarse en producción | `Program.cs`, configuración | Completar revisión de despliegue |
| Baja | Observabilidad | No se encontró Application Insights o configuración equivalente | Repositorio | Incorporar logs y métricas centralizados |
| Baja | Infraestructura | Costos Azure no están disponibles | Repositorio | Registrar SKU, plan y periodo tras desplegar |

## 3. Problemas de arquitectura

- El monolito es apropiado para el alcance, aunque existen múltiples módulos dentro de una sola base.
- Los controladores y servicios están acoplados al DbContext central.
- La documentación histórica usa nombres y versiones que no siempre coinciden con el estado actual.
- Los archivos de respaldo pueden confundir la compilación, revisión o auditoría, aunque no se incluyen automáticamente por extensión.

## 4. Problemas de seguridad

- Se usa Identity, roles, claims y validación de estado.
- El OTP requiere una clave secreta fuera de desarrollo.
- Es necesario confirmar que todos los controladores sensibles tengan autorización explícita o heredada.
- Los secretos no deben quedar en archivos versionados.
- El almacenamiento de documentos requiere controles de acceso y persistencia.
- Debe verificarse HTTPS y configuración de cookies en el entorno de producción.

## 5. Problemas de base de datos

- LocalDB es una configuración de desarrollo.
- No se encontró una cadena remota en el repositorio.
- Existen migraciones EF Core suficientes para representar evoluciones conocidas.
- Debe verificarse el estado aplicado de SQL Server mediante `__EFMigrationsHistory`.
- La ruta de documentos no forma parte de la base de datos y requiere estrategia separada.

## 6. Rendimiento

La API de beneficiarios aplica paginación, conteo fijo, proyección y `AsNoTracking`. Los reportes usan caché en memoria. Falta ejecutar k6 y no debe afirmarse cumplimiento de umbrales sin resultados. La caché no sustituye una base distribuida ni una estrategia de escalado externo.

## 7. Configuración

La aplicación usa DI, configuración tipada parcial y App Settings. Los secretos reales no están presentes. Los parámetros de OTP, sesión, documentos y notificaciones están parcialmente distribuidos entre `appsettings.json`, configuración de desarrollo y variables de entorno.

## 8. Despliegue

No se verificó Azure. Los comentarios son compatibles con App Service, pero no prueban su uso. No hay pipeline ni URL. La documentación debe mantenerse como propuesta hasta obtener evidencia.

## 9. Mejoras prioritarias

1. Configurar y probar secretos de producción.
2. Desplegar y documentar un entorno de Azure.
3. Levantar Playwright y ejecutar E2E.
4. Ejecutar k6 o una prueba de carga equivalente.
5. Mover documentos a almacenamiento persistente protegido.
6. Centralizar logs y alertas.
7. Separar scripts SQL históricos de migraciones EF vigentes.
8. Actualizar referencias .NET 9 a .NET 10.
9. Revisar control de autorización en todos los controladores.
10. Retirar archivos de respaldo del repositorio.
