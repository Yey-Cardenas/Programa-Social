# beneficiary-notifications Specification

## Purpose

Mantener informados a los beneficiarios mediante un canal externo de mensajería.

## Requirements

### Requirement: Crear notificaciones de revalidación
El sistema SHALL crear notificaciones para revalidaciones pendientes elegibles, evitar duplicarlas por revalidación y limitar la creación a 200 por ciclo.

#### Scenario: Revalidación pendiente sin notificación previa
- **WHEN** se procesa un ciclo con una revalidación pendiente elegible
- **THEN** el sistema crea una notificación pendiente, solicita su envío al adaptador y registra el resultado

#### Scenario: Revalidación ya notificada
- **WHEN** se procesa nuevamente una revalidación que ya tiene una notificación
- **THEN** el sistema no crea una segunda notificación para esa revalidación

#### Scenario: Tope por ciclo
- **WHEN** hay más de 200 revalidaciones elegibles sin notificación
- **THEN** el sistema crea como máximo 200 notificaciones durante ese ciclo

### Requirement: Procesar resultados del adaptador simulado
El sistema SHALL conservar el estado fallido y la fecha del último intento cuando el adaptador simulado devuelve un fallo o lanza una excepción, y SHALL permitir hasta tres reintentos posteriores al intento inicial.

#### Scenario: Envío simulado exitoso
- **WHEN** el adaptador simulado confirma el envío
- **THEN** el sistema marca la notificación como enviada, registra la fecha de envío y la retira de la cola activa

#### Scenario: Fallo y reintentos disponibles
- **WHEN** el adaptador devuelve un resultado fallido dentro del límite de intentos
- **THEN** el sistema conserva el estado fallido y permite solicitar un reintento posterior

#### Scenario: Reintentos agotados
- **WHEN** ya se realizaron el intento inicial y tres reintentos
- **THEN** el sistema rechaza un reintento adicional y no mantiene la notificación en la cola activa
