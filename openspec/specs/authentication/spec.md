# authentication Specification

## Purpose

Autenticar a los usuarios y aplicar el estado de la cuenta antes de permitir el acceso a funciones protegidas.

## Requirements

### Requirement: Iniciar sesión y explicar el resultado
El sistema SHALL permitir iniciar sesión con nombre de usuario o correo y SHALL diferenciar los mensajes de cuenta inactiva, bloqueada o no habilitada de las credenciales incorrectas.

#### Scenario: Credenciales válidas
- **WHEN** una cuenta activa y habilitada inicia sesión con nombre de usuario o correo y contraseña válidos
- **THEN** el sistema crea la sesión y redirige al destino local solicitado o a Inicio

#### Scenario: Usuario desconocido o contraseña incorrecta
- **WHEN** el identificador no existe o la contraseña no coincide
- **THEN** el sistema rechaza el acceso y muestra el mismo mensaje genérico para ambos casos

#### Scenario: Cuenta desactivada o no habilitada
- **WHEN** la cuenta está inactiva o Identity no permite iniciar sesión
- **THEN** el sistema rechaza el acceso y muestra el mensaje específico correspondiente

### Requirement: Rechazar cuentas bloqueadas
El sistema SHALL habilitar el bloqueo por fallos para las cuentas configuradas con `LockoutEnabled` y SHALL informar cuando Identity indica que la cuenta está bloqueada.

#### Scenario: Cuenta bloqueada
- **WHEN** Identity devuelve un estado de bloqueo para la cuenta
- **THEN** el sistema no crea sesión y muestra el mensaje de bloqueo temporal

#### Scenario: Cuenta no bloqueada con credenciales correctas
- **WHEN** una cuenta habilitada que no está bloqueada presenta credenciales válidas
- **THEN** el sistema permite iniciar sesión

### Requirement: Cambiar contraseña temporal y cerrar sesión
El sistema SHALL exigir el cambio de contraseña en cuentas marcadas para ese cambio y SHALL permitir al usuario autenticado cerrar su sesión.

#### Scenario: Cambio de contraseña exitoso
- **WHEN** el usuario proporciona su contraseña actual y una contraseña nueva válida confirmada
- **THEN** el sistema guarda la nueva contraseña, elimina la obligación de cambio y actualiza la sesión

#### Scenario: Cambio inválido o cuenta inactiva
- **WHEN** falla la política de contraseña, la confirmación no coincide o la cuenta dejó de estar activa
- **THEN** el sistema no completa el cambio y no habilita otras acciones protegidas

#### Scenario: Cerrar sesión
- **WHEN** el usuario autenticado solicita cerrar sesión
- **THEN** el sistema termina la sesión y redirige a Inicio
