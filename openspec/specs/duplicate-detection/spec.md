# duplicate-detection Specification

## Purpose

Evitar inscripciones activas duplicadas y dar al personal municipal un flujo de revisión.

## Requirements

### Requirement: Detectar DNI duplicado
El sistema SHALL validar que el DNI tenga ocho dígitos y SHALL considerar duplicado únicamente un DNI asociado a un beneficiario activo, sin limitar la búsqueda al comité que inicia el registro.

#### Scenario: DNI registrado en otro comité
- **WHEN** se intenta registrar un DNI activo que pertenece a otro comité
- **THEN** el sistema rechaza el alta automática y crea una alerta pendiente con los datos solicitados

#### Scenario: DNI activo en el mismo comité
- **WHEN** se intenta registrar un DNI que ya tiene una inscripción activa en el mismo comité
- **THEN** el sistema no crea una segunda inscripción activa y deja la alerta disponible para revisión

#### Scenario: DNI corresponde a un registro inactivo
- **WHEN** el DNI coincide únicamente con beneficiarios inactivos
- **THEN** el sistema permite continuar con el registro sin contar una inscripción activa duplicada

#### Scenario: DNI inválido
- **WHEN** se consulta la existencia de un DNI vacío o que no contiene exactamente ocho dígitos numéricos
- **THEN** el sistema rechaza la consulta con un error de validación

### Requirement: Evaluar duplicados
El sistema SHALL permitir únicamente al personal municipal listar y resolver alertas pendientes como duplicado confirmado o falso positivo.

#### Scenario: Resolución registrada
- **WHEN** personal municipal resuelve una alerta pendiente
- **THEN** el sistema guarda el estado, el usuario que resolvió y la fecha UTC

#### Scenario: Confirmar duplicado
- **WHEN** personal municipal confirma una alerta pendiente
- **THEN** el sistema guarda el estado, el usuario que resolvió y la fecha UTC

#### Scenario: Descartar falso positivo
- **WHEN** personal municipal descarta una alerta pendiente
- **THEN** el sistema la marca como falso positivo y conserva quién y cuándo la resolvió

#### Scenario: Resolver una alerta inexistente o ya resuelta
- **WHEN** se intenta resolver una alerta que no existe o ya no está pendiente
- **THEN** el sistema no cambia el estado y comunica que la alerta no está disponible
