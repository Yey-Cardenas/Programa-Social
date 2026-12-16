# Arquitectura Azure propuesta

## Alcance

Este documento describe una arquitectura objetivo compatible con el sistema. **No confirma una arquitectura existente ni recursos ya creados**.

```mermaid
flowchart LR
  U["Usuarios y ciudadanos"] --> EDGE["HTTPS / Azure Front Door o App Service"]
  EDGE --> APP["Azure App Service<br/>ASP.NET Core MVC .NET 10"]
  APP --> DB[("Azure SQL Database")]
  APP --> KV["Azure Key Vault"]
  APP --> SMS["Proveedor Telesign"]
  APP --> DOC["Azure Blob Storage"]
  APP --> LOG["Application Insights / Log Analytics"]
```

## Componentes candidatos

| Componente | Propósito | Estado |
|---|---|---|
| Azure App Service | Alojar la aplicación web | No evidenciado |
| Azure SQL Database | Persistir datos y Identity | No evidenciado |
| Azure Key Vault | Proteger secretos | No evidenciado |
| Azure Blob Storage | Guardar documentos persistentes | No implementado |
| Application Insights | Telemetría y errores | No evidenciado |
| GitHub Actions | CI/CD | No evidenciado |

## Comunicaciones

- Cliente y App Service: HTTPS.
- App Service y SQL: TLS mediante cadena de conexión segura.
- App Service y Key Vault: identidad administrada recomendada.
- Aplicación y proveedor SMS: HTTPS desde `TelesignSmsSender`.
- Aplicación y almacenamiento de documentos: actualmente almacenamiento de sistema de archivos; Blob Storage requiere implementación.

## Controles recomendados

- Usar secretos de Azure Key Vault o App Settings cifrados.
- Denegar acceso público SQL cuando no sea necesario y habilitar reglas mínimas.
- Mantener `HttpsOnly`, `AlwaysOn` si corresponde y autenticación robusta.
- Configurar diagnóstico, alertas y copias de seguridad administradas por Azure.
- Separar entornos de desarrollo, prueba y producción.
- Aplicar identidad administrada y acceso sin credenciales para recursos Azure.
