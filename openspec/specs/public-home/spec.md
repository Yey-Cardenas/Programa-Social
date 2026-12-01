# public-home Specification

## Purpose

Presentar la página inicial a visitantes sin exponer cifras de beneficiarios o programas.

## Requirements

### Requirement: Ocultar cifras a visitantes anónimos
El sistema SHALL mostrar la página de inicio a visitantes anónimos con el resumen de beneficiarios, programas y comités sin valores, sin cargar los datos del resumen ni invocar el servicio de reportes.

#### Scenario: Visitante anónimo abre Inicio
- **WHEN** una persona sin sesión solicita la página de inicio
- **THEN** el sistema devuelve la vista con los totales y el desglose por comité en `null`

#### Scenario: Límite de consulta pública
- **WHEN** una persona anónima solicita Inicio
- **THEN** el controlador no consulta el servicio de reportes ni ejecuta consultas para cargar los datos del resumen
