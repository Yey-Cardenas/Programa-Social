# Spec Delta

## REMOVED Requirements

### Requirement: Mostrar cobertura geográfica
El sistema SHALL mostrar beneficiarios activos por zona o distrito.

#### Scenario: Consulta de cobertura
- **WHEN** personal municipal autorizado consulta el mapa
- **THEN** visualiza cantidades y zonas sobre-atendidas o desatendidas

**Reason**: El código agrupa beneficiarios por comité y programa, pero no contiene coordenadas ni una visualización geográfica.
**Migration**: Utilizar el requisito agregado de consulta de cobertura resumida por comité y programa; la cartografía queda pendiente.

## MODIFIED Requirements

### Requirement: Exportar información
El sistema SHALL permitir a usuarios autorizados descargar un reporte CSV de cobertura con conteos de beneficiarios activos e inactivos por comité y programa, respetando el alcance del usuario.

#### Scenario: Exportación autorizada
- **WHEN** personal municipal solicita la exportación de cobertura
- **THEN** el sistema devuelve un archivo CSV codificado en UTF-8 con los conteos permitidos

#### Scenario: Dirigente exporta cobertura
- **WHEN** un dirigente solicita la exportación aun indicando otro comité
- **THEN** el sistema incluye únicamente el comité asociado a su cuenta

#### Scenario: Usuario anónimo o sin rol
- **WHEN** un usuario no autorizado solicita el reporte
- **THEN** el sistema rechaza el acceso y no entrega el archivo

## ADDED Requirements

### Requirement: Consultar cobertura resumida
El sistema SHALL mostrar conteos de beneficiarios activos e inactivos agrupados por comité y programa, con filtro por comité cuando corresponda.

#### Scenario: Consulta con datos
- **WHEN** un usuario autorizado consulta la cobertura dentro de su alcance
- **THEN** el sistema muestra los conteos disponibles de comités y programas

#### Scenario: Comité o programa sin beneficiarios
- **WHEN** un comité o programa no tiene beneficiarios asociados
- **THEN** el sistema muestra el grupo con conteo cero

