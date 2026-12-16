# Despliegue en Microsoft Azure

## Estado de evidencia

**No existe evidencia suficiente en el repositorio para afirmar que el sistema se encuentra desplegado en Microsoft Azure.** Se encontraron referencias a Azure App Service y Azure SQL Database en documentación y comentarios, pero no una URL pública, recurso, plan, publicación de Visual Studio, workflow de GitHub Actions, pipeline ni confirmación de ejecución.

## Evidencias encontradas

- `Proyecto/Program.cs` configura `ForwardedHeaders` para un escenario detrás del load balancer de Azure App Service.
- El comentario de `InscripcionController.cs` refiere comportamiento de cookies `Secure=true` en Azure.
- `TelesignSmsSender.cs` indica variables de entorno o App Settings de Azure.
- `migration_azure.sql` contiene scripts SQL exportados, pero su presencia no demuestra que hayan sido aplicados.
- `appsettings.json` contiene un placeholder vacío para `Otp:ClaveSecreta`.
- No se encontró `.github/workflows`.

## Recursos no verificables

| Recurso | Estado |
|---|---|
| App Service / contenedor | Pendiente de confirmación |
| URL pública | Pendiente de confirmación |
| Azure SQL Database | Pendiente de confirmación |
| Key Vault | Pendiente de configuración/evidencia |
| Application Insights | No encontrado |
| GitHub Actions | No encontrado |
| Azure Deployment Center | No encontrado |
| Certificado SSL | No verificable |
| Costo | No disponible |

## Preparación técnica identificada

- Aplicación: ASP.NET Core `.NET 10`.
- Base de datos: SQL Server mediante EF Core.
- Migraciones: varias migraciones disponibles en `Proyecto/Data/Migrations`.
- Producción: requiere `Otp:ClaveSecreta` con al menos 32 bytes.
- SMS: `TelesignSmsSender` se selecciona fuera de desarrollo.
- HTTPS: el código no fuerza HTTPS directamente; debe quedar respaldado por la configuración de Azure y/o redirección adicional.
- Documentos: requiere una ruta persistente y segura definida fuera del equipo local.

## Proceso recomendado, no demostrado

1. Crear o identificar un App Service Linux/Windows compatible con .NET 10.
2. Configurar HTTPS y dominio.
3. Crear o identificar Azure SQL Database y aplicar firewall/restricciones.
4. Configurar `ConnectionStrings__DefaultConnection` como secreto App Setting.
5. Configurar `Otp__ClaveSecreta`, parámetros OTP y credenciales Telesign mediante Key Vault o App Settings.
6. Configurar `Documentos__RutaBase` sobre almacenamiento persistente, preferentemente Azure Blob Storage.
7. Aplicar las migraciones EF Core controladamente.
8. Publicar desde GitHub Actions, Visual Studio o Azure Deployment Center.
9. Ejecutar pruebas de salud, login, OTP, CRUD, base de datos y permisos.
10. Registrar URL, versión, recurso, resultado y evidencia de despliegue.
