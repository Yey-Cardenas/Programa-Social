# beneficiary-api Specification

## Purpose

Exponer operaciones REST para consultar y mantener beneficiarios, aplicando autorización por rol y alcance de comité.

## Requirements

### Requirement: Consultar beneficiarios mediante REST
El sistema SHALL exponer operaciones autenticadas para listar beneficiarios y consultar un beneficiario por DNI o identificador, respondiendo `200` al completar las consultas y `404` cuando el registro no existe dentro del alcance autorizado.

#### Scenario: Consulta correcta
- **WHEN** un usuario autenticado con rol permitido consulta la lista o un beneficiario existente
- **THEN** la API responde `200` con los datos serializados como `BeneficiarioDto`

#### Scenario: Beneficiario inexistente o fuera del alcance
- **WHEN** el usuario consulta un DNI o identificador que no existe en su alcance
- **THEN** la API responde `404`

### Requirement: Crear, actualizar e inactivar beneficiarios por REST
El sistema SHALL permitir crear con `POST`, actualizar con `PUT` e inactivar con `PATCH`, usando `201`, `204` y los errores correspondientes a validación, autorización, ausencia o conflicto.

#### Scenario: Operación correcta
- **WHEN** un usuario autorizado crea, actualiza o inactiva un beneficiario válido dentro de su alcance
- **THEN** la API responde respectivamente `201`, `204` o `204`

#### Scenario: Validación incorrecta
- **WHEN** el cuerpo no satisface las validaciones del DTO o la clave `Idempotency-Key` del `POST` no es un UUID válido
- **THEN** la API responde `400`

#### Scenario: Sin autenticación
- **WHEN** un usuario anónimo llama a un endpoint protegido
- **THEN** la API responde `401`

#### Scenario: Rol o comité sin autorización
- **WHEN** el usuario no tiene uno de los roles admitidos o intenta escribir fuera del comité asignado
- **THEN** la API responde `403`

#### Scenario: Registro inexistente al modificar
- **WHEN** se intenta actualizar o inactivar un identificador que no existe en el alcance permitido
- **THEN** la API responde `404`

#### Scenario: DNI duplicado activo o clave idempotente reutilizada con otros datos
- **WHEN** se intenta crear un DNI activo ya inscrito o se reutiliza una clave local con contenido distinto
- **THEN** la API responde `409`

### Requirement: Respetar idempotencia de altas offline por API
El sistema SHALL reconocer una clave `Idempotency-Key` ya registrada por el mismo usuario y devolver el beneficiario previamente creado cuando la huella de contenido coincide.

#### Scenario: Reintento idéntico
- **WHEN** el usuario reenvía una clave local válida con el mismo contenido registrado
- **THEN** la API responde `201` con el beneficiario previamente creado sin crear una inscripción duplicada

#### Scenario: Reintento con contenido diferente
- **WHEN** el usuario reenvía la clave local con contenido distinto
- **THEN** la API responde `409` y no reemplaza el registro original
