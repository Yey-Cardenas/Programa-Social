# leader-accounts Specification

## Purpose

Administrar las cuentas de dirigentes y vincular cada cuenta con el comité que puede gestionar.

## Requirements

### Requirement: Crear cuenta de dirigente
El sistema SHALL permitir a `PersonalSubGerencia` crear una cuenta de dirigente para un comité activo, asignarle el rol `DirigenteComite` y generar una contraseña temporal de 12 caracteres.

#### Scenario: Cuenta creada
- **WHEN** personal municipal envía un usuario, correo y comité activo válidos
- **THEN** el sistema crea la cuenta habilitada, vincula el comité, asigna el rol y exige cambiar la contraseña al iniciar sesión

#### Scenario: Comité inexistente o inactivo
- **WHEN** se intenta crear la cuenta con un comité inexistente o inactivo
- **THEN** el sistema rechaza la operación y no crea la cuenta

#### Scenario: Identidad duplicada
- **WHEN** el usuario o correo ya está registrado o no cumple la política de identidad
- **THEN** el sistema devuelve los errores de Identity y no confirma una creación parcial

### Requirement: Cambiar o restablecer contraseña temporal
El sistema SHALL exigir el cambio de la contraseña temporal antes de permitir al dirigente acceder a otras acciones protegidas y SHALL permitir a personal municipal restablecerla.

#### Scenario: Cambio obligatorio
- **WHEN** el dirigente inicia sesión con una contraseña temporal válida
- **THEN** el sistema lo redirige al formulario de cambio y bloquea las demás acciones mientras `DebeCambiarContrasena` esté activo

#### Scenario: Restablecimiento municipal
- **WHEN** personal municipal restablece la contraseña de un dirigente existente
- **THEN** el sistema genera una nueva contraseña temporal y vuelve a exigir su cambio

#### Scenario: Contraseña nueva inválida
- **WHEN** la contraseña nueva no satisface la política o la confirmación no coincide
- **THEN** el sistema muestra errores y mantiene pendiente el cambio obligatorio

### Requirement: Desactivar cuenta de dirigente
El sistema SHALL permitir a personal municipal desactivar una cuenta de dirigente sin eliminarla y actualizar sus datos de auditoría.

#### Scenario: Cuenta desactivada
- **WHEN** personal municipal desactiva una cuenta de dirigente existente
- **THEN** el sistema marca la cuenta inactiva y actualiza usuario y fecha de modificación

#### Scenario: Cuenta inexistente o que no es de dirigente
- **WHEN** se intenta desactivar una cuenta inexistente o sin rol de dirigente
- **THEN** el sistema rechaza la operación e informa que no encontró una cuenta de dirigente
