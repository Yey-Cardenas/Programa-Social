# offline-beneficiary-registration Specification

## Purpose

Permitir el trabajo del dirigente en zonas sin conectividad confiable.

## Requirements

### Requirement: Registrar sin conexión
El sistema SHALL permitir que el formulario de alta almacene localmente DNI, nombres, apellidos, dirección y comité cuando no haya conexión y SHALL mantener una cola identificada por UUID local.

#### Scenario: Registro sin conexión
- **WHEN** un usuario autenticado envía datos válidos mientras el dispositivo no tiene conexión
- **THEN** la aplicación guarda los campos permitidos en IndexedDB, muestra el elemento pendiente y conserva su UUID local

#### Scenario: Almacenamiento local no disponible
- **WHEN** el navegador no ofrece service worker o IndexedDB, o no puede abrir la base local
- **THEN** la aplicación desactiva el modo offline y conserva el flujo de registro en línea

#### Scenario: Usuario cierra sesión
- **WHEN** el usuario cierra sesión desde la aplicación
- **THEN** la aplicación intenta borrar la cola local y la caché dinámica antes de enviar el formulario de salida

#### Scenario: Conectividad recuperada
- **WHEN** la aplicación detecta que se recuperó la conexión
- **THEN** intenta sincronizar los registros pendientes conservando sus claves locales para los reintentos

### Requirement: Validar al sincronizar
El sistema SHALL enviar los registros pendientes a la API usando la misma clave idempotente por usuario en cada reintento, procesando como máximo 50 elementos por ejecución.

#### Scenario: Registro local duplicado
- **WHEN** la API responde `409` porque el DNI está activo o la clave idempotente se reutilizó con contenido diferente
- **THEN** la aplicación conserva el registro local marcado para revisión y no lo reenvía automáticamente

#### Scenario: Sincronización aceptada
- **WHEN** la API acepta un registro pendiente
- **THEN** la aplicación elimina el elemento local y muestra el resultado de sincronización

#### Scenario: Sesión expirada
- **WHEN** la API responde 401 durante la sincronización
- **THEN** la aplicación conserva el elemento en la cola y solicita iniciar sesión para continuar

#### Scenario: DNI duplicado u otro conflicto
- **WHEN** la API responde 409 por un DNI duplicado o una clave idempotente con contenido distinto
- **THEN** la aplicación conserva el elemento marcado para revisión y no lo reenvía automáticamente

#### Scenario: Reenvío con la misma clave y contenido
- **WHEN** el servidor recibe de nuevo la clave local del mismo usuario con los mismos datos
- **THEN** devuelve el resultado guardado y no crea un segundo beneficiario
