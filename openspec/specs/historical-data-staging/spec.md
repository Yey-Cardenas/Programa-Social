# historical-data-staging Specification

## Purpose

Depurar padrones históricos antes de incorporarlos al padrón principal.

## Requirements

### Requirement: Importar padrones históricos
El sistema SHALL permitir a personal municipal cargar archivos CSV de hasta 5 MB y 5,000 filas a staging, validar sus encabezados y datos, y marcar las filas válidas o con error sin modificar el padrón principal.

#### Scenario: Archivo importado
- **WHEN** personal municipal importa un archivo CSV admitido
- **THEN** el sistema clasifica los registros válidos e inválidos y conserva el lote en staging sin modificar el padrón

#### Scenario: Archivo CSV válido
- **WHEN** personal municipal carga un CSV con encabezados reconocidos y filas válidas
- **THEN** el sistema crea un lote revisable y conserva las filas en staging

#### Scenario: Fila inválida o duplicada
- **WHEN** una fila tiene DNI inválido, comité inexistente, campos incompletos o DNI repetido en el archivo
- **THEN** el sistema marca esa fila con error y no la incorpora al padrón

#### Scenario: Formato o tamaño no admitido
- **WHEN** el archivo no es CSV UTF-8, está vacío, supera 5 MB o excede 5,000 filas
- **THEN** el sistema rechaza la carga e informa el motivo

### Requirement: Aprobar depuración
El sistema SHALL permitir a personal municipal aprobar una sola vez un lote cargado, importar únicamente filas válidas con comité activo, registrar auditoría y limitar el lote a 500 beneficiarios válidos.

#### Scenario: Consolidación autorizada
- **WHEN** personal municipal aprueba un lote cargado que cumple las validaciones
- **THEN** el sistema incorpora las filas válidas, conserva la auditoría y marca el lote como aprobado

#### Scenario: Lote válido de hasta 500 registros
- **WHEN** personal municipal aprueba un lote cargado con hasta 500 filas válidas y sin conflictos vigentes
- **THEN** el sistema importa las filas válidas, conserva la auditoría y marca el lote como aprobado

#### Scenario: Más de 500 filas válidas
- **WHEN** el lote contiene 501 o más filas válidas
- **THEN** el sistema rechaza la aprobación sin importar ninguna fila y mantiene el lote cargado

#### Scenario: Conflicto detectado al aprobar
- **WHEN** un DNI del lote ya tiene una inscripción activa o un comité dejó de estar activo
- **THEN** el sistema revierte la operación completa y no importa parcialmente el lote

#### Scenario: Aprobación repetida
- **WHEN** se solicita aprobar nuevamente un lote ya aprobado
- **THEN** el sistema devuelve el resultado original y no vuelve a importar los beneficiarios
