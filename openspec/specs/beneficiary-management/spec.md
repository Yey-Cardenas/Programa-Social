# beneficiary-management Specification

## Purpose

Permitir registrar y mantener un padrón municipal único y vigente de beneficiarios.

## Requirements

### Requirement: Registrar beneficiario
El sistema SHALL aceptar el registro de un beneficiario cuando el DNI tenga exactamente ocho dígitos, los datos requeridos sean válidos y no exista otra inscripción activa con ese DNI.

#### Scenario: Registro válido
- **WHEN** un dirigente registra un DNI válido que no tiene otra inscripción activa
- **THEN** el sistema crea el beneficiario activo y registra la operación con usuario, fecha UTC y motivo

#### Scenario: DNI ya activo
- **WHEN** un usuario autorizado intenta registrar un DNI que ya tiene una inscripción activa
- **THEN** el sistema no crea otro beneficiario y registra una alerta pendiente para revisión

### Requirement: Mantener beneficiarios desde la interfaz y la API
El sistema SHALL permitir a los usuarios autenticados y autorizados consultar, registrar, editar e inactivar beneficiarios dentro del alcance de su comité.

#### Scenario: Consulta de beneficiarios autorizada
- **WHEN** un usuario autenticado consulta beneficiarios dentro del alcance permitido
- **THEN** el sistema devuelve únicamente los registros que puede administrar

#### Scenario: Edición válida
- **WHEN** un usuario autorizado modifica datos válidos de un beneficiario existente
- **THEN** el sistema persiste los cambios y registra la operación en el historial

#### Scenario: Inactivación con motivo
- **WHEN** un usuario autorizado inactiva un beneficiario e informa un motivo
- **THEN** el sistema conserva el registro, lo marca inactivo y registra la operación

#### Scenario: Dirigente consulta beneficiarios de su comité
- **WHEN** un dirigente consulta el padrón de beneficiarios
- **THEN** el sistema limita los resultados al comité asociado y pagina la lista

#### Scenario: Acceso a otro comité
- **WHEN** un dirigente intenta consultar o editar un beneficiario de otro comité
- **THEN** el sistema rechaza la operación o responde como recurso no encontrado sin exponer el registro

### Requirement: Validar datos de formulario de beneficiario
El sistema SHALL requerir DNI, nombres, apellidos y comité en el formulario de alta; la dirección SHALL ser opcional y el DNI SHALL contener exactamente ocho dígitos numéricos.

#### Scenario: DNI con formato válido
- **WHEN** el usuario proporciona los cuatro campos obligatorios con valores válidos
- **THEN** el sistema permite continuar con el registro sin exigir dirección

#### Scenario: DNI con formato inválido
- **WHEN** el usuario envía un DNI distinto de ocho dígitos o un comité inexistente
- **THEN** el sistema muestra el error de validación y no guarda el beneficiario

#### Scenario: DNI o comité inválidos
- **WHEN** el usuario envía un DNI con formato incorrecto o un comité inexistente
- **THEN** el sistema muestra el error de validación y no guarda el beneficiario

### Requirement: Inactivar beneficiario
El sistema SHALL inactivar un beneficiario activo sin eliminar su registro y SHALL exigir un motivo de hasta 500 caracteres.

#### Scenario: Inactivación autorizada
- **WHEN** un dirigente autorizado inactiva un beneficiario e indica el motivo
- **THEN** el sistema conserva el registro histórico, marca al beneficiario como inactivo y registra la operación

#### Scenario: Inactivación sin motivo
- **WHEN** un usuario intenta inactivar un beneficiario sin indicar un motivo
- **THEN** el sistema rechaza la operación y conserva el estado activo

#### Scenario: Inactivación con motivo
- **WHEN** un dirigente autorizado inactiva un beneficiario de su comité e indica el motivo
- **THEN** el sistema conserva el registro, lo marca inactivo y audita la operación

#### Scenario: Motivo ausente o beneficiario fuera del alcance
- **WHEN** el motivo está vacío o el beneficiario no pertenece al comité del dirigente
- **THEN** el sistema rechaza la operación y no cambia el estado del beneficiario

### Requirement: Auditoría de cambios
El sistema SHALL registrar para cada alta, modificación e inactivación el usuario responsable, la fecha UTC, la operación y el motivo.

#### Scenario: Alta, modificación o baja
- **WHEN** se completa una alta, modificación o inactivación autorizada
- **THEN** el historial conserva la operación, el usuario responsable, la fecha UTC y el motivo

#### Scenario: Consulta de historial
- **WHEN** personal municipal autorizado consulta el historial de un beneficiario
- **THEN** el sistema permite revisar las operaciones registradas

#### Scenario: Cambio auditado
- **WHEN** un usuario autorizado completa una operación sobre un beneficiario
- **THEN** el historial conserva la operación, el usuario, la fecha y el motivo

#### Scenario: Consulta de historial fuera del alcance
- **WHEN** un usuario intenta consultar el historial de un beneficiario que no puede consultar
- **THEN** el sistema no entrega el historial
