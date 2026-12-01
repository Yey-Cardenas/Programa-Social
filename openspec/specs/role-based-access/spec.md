# role-based-access Specification

## Purpose

Restringir funciones e información según credenciales, rol y comité.

## Requirements

### Requirement: Restringir beneficiarios por comité
El sistema SHALL limitar las operaciones de un usuario `DirigenteComite` a su comité asociado y SHALL permitir a `PersonalSubGerencia` operar entre comités.

#### Scenario: Dirigente consulta su comité
- **WHEN** un dirigente consulta beneficiarios o reportes
- **THEN** el sistema limita los resultados al comité vinculado a su cuenta

#### Scenario: Dirigente intenta modificar otro comité
- **WHEN** un dirigente solicita un beneficiario o recurso de otro comité
- **THEN** el sistema rechaza la operación o no revela el recurso

#### Scenario: Personal municipal consulta todos los comités
- **WHEN** un usuario `PersonalSubGerencia` consulta información de un comité distinto
- **THEN** el sistema permite la operación dentro de las funciones autorizadas

### Requirement: Proteger la API REST de beneficiarios
El sistema SHALL exigir autenticación y uno de los roles autorizados para las operaciones REST de beneficiarios, y SHALL aplicar el alcance del comité.

#### Scenario: Operación sin autenticación
- **WHEN** un cliente anónimo solicita una operación REST protegida
- **THEN** el sistema rechaza la solicitud sin crear ni modificar datos

#### Scenario: Operación autorizada
- **WHEN** un usuario autenticado con rol permitido solicita una operación sobre un recurso dentro de su alcance
- **THEN** el sistema procesa la solicitud

#### Scenario: Solicitud autenticada y autorizada
- **WHEN** un dirigente solicita una operación sobre su comité o personal municipal realiza una operación permitida
- **THEN** el sistema procesa la solicitud

#### Scenario: Solicitud anónima o fuera del rol
- **WHEN** un cliente anónimo solicita una operación protegida
- **THEN** el sistema rechaza la solicitud sin crear ni modificar datos

#### Scenario: Rol válido con comité ajeno
- **WHEN** un dirigente solicita una operación sobre otro comité
- **THEN** el sistema deniega el acceso sin revelar los datos del otro comité

### Requirement: Iniciar sesión
El sistema SHALL autenticar por nombre de usuario o correo y SHALL habilitar únicamente las funciones correspondientes al rol y al comité del usuario.

#### Scenario: Credenciales válidas de dirigente
- **WHEN** un dirigente activo inicia sesión con credenciales válidas
- **THEN** el sistema crea la sesión y dirige al cambio obligatorio de contraseña si la cuenta así lo requiere

#### Scenario: Credenciales válidas de personal municipal
- **WHEN** personal municipal activo inicia sesión con credenciales válidas
- **THEN** el sistema crea la sesión y redirige al destino local o a Inicio

#### Scenario: Credenciales válidas
- **WHEN** un usuario activo y habilitado inicia sesión con credenciales válidas
- **THEN** el sistema crea la sesión y redirige al destino local solicitado o a la página de inicio

#### Scenario: Credenciales inválidas o cuenta no habilitada
- **WHEN** las credenciales son incorrectas o la cuenta no está habilitada
- **THEN** el sistema rechaza el acceso y muestra el mensaje correspondiente sin crear una sesión

### Requirement: Administrar usuarios
El sistema SHALL permitir a `PersonalSubGerencia` crear cuentas de dirigentes vinculadas a un comité activo, restablecer sus contraseñas temporales y desactivar sus cuentas.

#### Scenario: Asignación de rol y comité
- **WHEN** personal municipal crea una cuenta de dirigente con un comité activo
- **THEN** el sistema asigna el rol de dirigente y conserva la relación usuario-comité

#### Scenario: Asignación de rol
- **WHEN** personal municipal crea una cuenta de dirigente mediante el flujo disponible
- **THEN** el sistema asigna el rol `DirigenteComite`

#### Scenario: Crear cuenta de dirigente
- **WHEN** personal municipal crea una cuenta con usuario, correo y comité activo válidos
- **THEN** el sistema asigna el rol de dirigente, vincula el comité y exige cambiar la contraseña al primer acceso

#### Scenario: Comité inválido o cuenta duplicada
- **WHEN** se solicita crear una cuenta con comité inexistente o inactivo, o con datos de identidad ya utilizados
- **THEN** el sistema rechaza la creación y no entrega una cuenta parcialmente creada

#### Scenario: Cambiar de rol no autorizado
- **WHEN** un dirigente intenta administrar cuentas o un usuario intenta asignar un rol fuera del flujo administrativo
- **THEN** el sistema deniega la operación
