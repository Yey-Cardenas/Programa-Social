# committee-management Specification

## Purpose

Administrar comités municipales y conservar sus relaciones con beneficiarios y dirigentes.

## Requirements

### Requirement: Administrar comités
El sistema SHALL permitir a `PersonalSubGerencia` listar, crear, editar y desactivar comités conservando su información histórica.

#### Scenario: Crear o editar comité válido
- **WHEN** personal municipal envía un nombre válido para un comité
- **THEN** el sistema guarda el comité y registra los datos de creación o actualización

#### Scenario: Desactivar comité
- **WHEN** personal municipal desactiva un comité existente
- **THEN** el sistema lo marca inactivo sin eliminar el registro

#### Scenario: Comité inexistente o rol no autorizado
- **WHEN** se solicita editar un comité inexistente o un usuario sin el rol municipal accede a la administración
- **THEN** el sistema responde como recurso no encontrado o deniega el acceso

### Requirement: Mantener nombres de comité únicos
El sistema SHALL rechazar nombres de comité duplicados después de quitar los espacios externos.

#### Scenario: Nombre único
- **WHEN** personal municipal crea o edita un comité con un nombre no usado por otro comité
- **THEN** el sistema persiste el nombre normalizado

#### Scenario: Nombre duplicado
- **WHEN** el nombre ya pertenece a otro comité
- **THEN** el sistema conserva los datos previos y muestra un error de duplicidad
