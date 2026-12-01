# periodic-revalidation Specification

## Purpose

Mantener vigente la información de los beneficiarios mediante revalidaciones periódicas.

## Requirements

### Requirement: Programar revalidación
El sistema SHALL generar una sola revalidación pendiente para cada beneficiario activo cuando venza el intervalo configurado desde el alta o la última revalidación completa; el intervalo predeterminado SHALL ser de seis meses.

#### Scenario: Periodo vencido
- **WHEN** un beneficiario activo alcanza el intervalo de revalidación
- **THEN** el sistema crea una solicitud pendiente con la fecha programada y la muestra dentro del alcance autorizado

#### Scenario: Intervalo todavía vigente
- **WHEN** el beneficiario aún no alcanza el intervalo desde el alta o la última revalidación completa
- **THEN** el sistema no crea una solicitud pendiente

#### Scenario: Configuración inválida
- **WHEN** el intervalo configurado es cero o negativo
- **THEN** el sistema informa un error de configuración en lugar de calcular una fecha inválida

### Requirement: Registrar resultado de revalidación
El sistema SHALL completar únicamente una revalidación pendiente y elegible, registrando usuario y fecha del resultado.

#### Scenario: Revalidación elegible
- **WHEN** un usuario autorizado revalida un beneficiario con solicitud pendiente dentro de su alcance
- **THEN** el sistema marca la solicitud como completa, registra usuario y fecha, y elimina o desvincula las notificaciones activas asociadas

#### Scenario: Solicitud no pendiente o fuera del comité
- **WHEN** se intenta completar una solicitud inexistente, no vencida, ya completada o de otro comité
- **THEN** el sistema no cambia la solicitud

### Requirement: Inactivar por revalidación vencida
El sistema SHALL permitir al personal municipal inactivar un beneficiario activo solo después de vencer el periodo de gracia configurado, cuyo valor predeterminado SHALL ser de 30 días.

#### Scenario: Periodo de gracia cumplido
- **WHEN** una revalidación sigue pendiente después del periodo de gracia
- **THEN** el sistema inactiva el beneficiario y registra el motivo de falta de revalidación

#### Scenario: Periodo de gracia no cumplido
- **WHEN** la solicitud aún está dentro del periodo de gracia, ya fue atendida o el beneficiario está inactivo
- **THEN** el sistema no inactiva al beneficiario
