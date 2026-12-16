# Modelo de base de datos

## 1. Motor

Microsoft SQL Server. El contexto usa EF Core 10 con Identity. En desarrollo, la cadena apunta a `MSSQLLocalDB`. No se confirmó Azure SQL Database como base desplegada.

## 2. Contexto central

`Proyecto.Data.AppDbContext` hereda de `IdentityDbContext<ApplicationUser>` y expone los conjuntos principales:

- Identity: usuarios y roles gestionados por ASP.NET Core Identity.
- Beneficiarios y comités.
- Programas e historial de cambios.
- Registros offline.
- Revalidaciones.
- Alertas de duplicados.
- Notificaciones.
- Lotes y filas de staging.
- Sesiones ciudadanas.
- Solicitudes de inscripción y revalidación.
- Documentos, bitácora y notificaciones ciudadanas.

## 3. Relaciones principales

```mermaid
erDiagram
  COMITE ||--o{ BENEFICIARIO : contiene
  COMITE ||--o{ APPLICATION_USER : asigna
  BENEFICIARIO }o--o{ PROGRAMA : participa
  BENEFICIARIO ||--o{ HISTORIAL_CAMBIO : registra
  BENEFICIARIO ||--o{ REVALIDACION : posee
  BENEFICIARIO ||--o{ ALERTA_DUPLICADO : coincide
  BENEFICIARIO ||--o{ NOTIFICACION : genera
  COMITE ||--o{ SOLICITUD_INSCRIPCION : destino
  COMITE ||--o{ SOLICITUD_REVALIDACION : destino
  BENEFICIARIO ||--o{ SOLICITUD_INSCRIPCION : aprobacion
  SOLICITUD_INSCRIPCION ||--o{ DOCUMENTO_ADJUNTO : adjunta
  LOTE_IMPORTACION ||--o{ FILA_IMPORTACION_STAGING : contiene
  SESION_CIUDADANA ||--o{ SOLICITUD_INSCRIPCION : autoriza
```

## 4. Índices y restricciones relevantes

- Nombre de comité único.
- DNI de beneficiario único cuando `Activo = 1`.
- Índice único compuesto para usuario e `IdLocal` de registros offline.
- Índice único de revalidación pendiente por beneficiario.
- Índice único de notificación por revalidación.
- Índice único por `BeneficiarioActivoId` cuando no es nulo.
- Índices por estado y fecha en alertas, notificaciones y lotes.
- Relaciones restrictivas para evitar eliminación accidental de entidades referenciadas.

## 5. Diccionario resumido

| Tabla/entidad | Campos relevantes | Llaves y reglas |
|---|---|---|
| `AspNetUsers` | Id, UserName, Email, ComiteId, Activo, DebeCambiarContrasena | Identity; FK opcional a comité |
| `Comites` | Id, Nombre, Activo, usuarios/beneficiarios | Nombre único |
| `Beneficiarios` | Id, DNI, nombres, apellidos, dirección, comité, activo | DNI único entre activos |
| `Programas` | Id, Nombre | Relación muchos a muchos con beneficiarios |
| `HistorialCambios` | Operación, motivo, usuario, fecha | FK a beneficiario |
| `Revalidaciones` | Beneficiario, estado, fechas, usuario | Una pendiente por beneficiario |
| `AlertasDuplicados` | DNI, nombres, dirección, estado, beneficiario/comité | Restricciones por eliminación |
| `LotesImportacion` | Usuario, estado, fechas y conteos | FK de usuario por Id |
| `FilasImportacionStaging` | Datos CSV, validación, lote, beneficiario creado | Contiene datos temporales |
| `SesionesCiudadanas` | DNI, token, OTP, vencimiento, intentos | Vínculo temporal ciudadano |
| `SolicitudesInscripcion` | DNI, datos personales, comité, programa, estado, seguimiento | Documento adjunto y resolución |
| `SolicitudesRevalidacion` | Datos de solicitud y estado | Relación con ciudadano/beneficiario |
| `DocumentosAdjuntos` | Nombre, tipo, ruta, tamaño, solicitud | Ruta física no portable |
| `BitacoraInscripcion` | Acción, solicitud, usuario, fecha, detalle | Trazabilidad |

## 6. Migraciones

Las migraciones están numeradas desde la creación inicial hasta la subsanación y notificaciones de ciudadanos. Incluyen cambios de comités, dirigentes, duplicados, revalidación, PWA, staging e inscripción digital. Los scripts SQL externos deben compararse con `__EFMigrationsHistory` antes de aplicarse.
