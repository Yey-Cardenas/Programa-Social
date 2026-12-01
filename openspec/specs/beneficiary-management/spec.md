# beneficiary-management Specification

## Purpose

Permitir registrar y mantener un padrón municipal único y vigente de beneficiarios.

## Requirements

### Requirement: Registrar beneficiario
El sistema SHALL requerir el DNI y los datos necesarios para identificar y ubicar al beneficiario y SHALL impedir que el mismo DNI tenga más de una inscripción activa.

#### Scenario: Registro válido
- **WHEN** un dirigente autorizado registra un DNI que no tiene otra inscripción activa
- **THEN** el sistema crea el beneficiario y mantiene la unicidad definida por la regla RN-02

#### Scenario: DNI ya activo
- **WHEN** un dirigente autorizado intenta registrar un DNI con inscripción activa
- **THEN** el sistema informa que existe un duplicado, rechaza el registro o la reactivación automáticos y deja el caso disponible para la revisión de duplicados

### Requirement: Mantener beneficiarios desde la interfaz y la API
El sistema SHALL permitir listar, registrar, editar e inactivar beneficiarios mediante la interfaz autorizada y la API REST.

#### Scenario: Consulta de beneficiarios autorizada
- **WHEN** un usuario autenticado consulta beneficiarios
- **THEN** el sistema aplica la restricción de comité correspondiente y devuelve únicamente los registros que puede administrar

#### Scenario: Edición válida
- **WHEN** un usuario autorizado modifica datos válidos de un beneficiario
- **THEN** el sistema conserva el beneficiario, aplica los cambios y registra la operación en el historial

#### Scenario: Inactivación con motivo
- **WHEN** un usuario autorizado solicita inactivar un beneficiario e informa el motivo
- **THEN** el sistema conserva el registro histórico, marca al beneficiario como inactivo y registra usuario, fecha y motivo

### Requirement: Validar datos de formulario de beneficiario
El sistema SHALL limitar a cinco los campos obligatorios del formulario de alta y SHALL exigir un DNI compuesto exactamente por ocho dígitos.

#### Scenario: DNI con formato válido
- **WHEN** el usuario registra un beneficiario cuyo DNI contiene exactamente ocho dígitos
- **THEN** el sistema acepta el valor para continuar con las validaciones del registro

#### Scenario: DNI con formato inválido
- **WHEN** el usuario registra un DNI vacío, con menos o más de ocho dígitos o con caracteres no numéricos
- **THEN** el sistema rechaza la operación y presenta el error de validación sin guardar el beneficiario

### Requirement: Inactivar beneficiario
El sistema SHALL permitir inactivar beneficiarios por fallecimiento, cambio de condición o inasistencia prolongada.

#### Scenario: Inactivación autorizada
- **WHEN** un dirigente autorizado inactiva un beneficiario e indica el motivo
- **THEN** el beneficiario deja de contar como activo y el cambio queda registrado

#### Scenario: Inactivación sin motivo
- **WHEN** un usuario intenta inactivar un beneficiario sin indicar un motivo
- **THEN** el sistema rechaza la operación y conserva el estado activo del beneficiario

### Requirement: Auditoría de cambios
El sistema SHALL persistir usuario, fecha y motivo para cada modificación relevante del padrón.

#### Scenario: Alta, modificación o baja
- **WHEN** se completa una alta, modificación o inactivación autorizada
- **THEN** el historial conserva la operación, el usuario responsable, la fecha UTC y el motivo

#### Scenario: Consulta de historial
- **WHEN** personal municipal autorizado consulta un beneficiario
- **THEN** puede revisar las altas, bajas y modificaciones registradas
