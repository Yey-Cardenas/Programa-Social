# Diagramas UML

Los siguientes diagramas representan elementos encontrados en el código o especificados como comportamiento implementable. No representan servicios externos no verificados.

## Casos de uso

```mermaid
flowchart LR
  D["Dirigente"] --> DU["Gestionar beneficiarios"]
  D --> DO["Registrar operación offline"]
  D --> DC["Consultar cobertura"]

  P["Personal municipal"] --> PU["Administrar comités"]
  P --> PD["Resolver duplicados"]
  P --> PI["Aprobar staging"]
  P --> PR["Gestionar revalidación"]
  P --> PS["Revisar solicitudes digitales"]
  P --> PN["Registrar notificaciones"]

  C["Ciudadano"] --> CI["Presentar inscripción"]
  C --> CR["Presentar revalidación"]
  C --> CO["Consultar seguimiento"]
  C --> CS["Subsanar observación"]

  DU --> SYS["Sistema de gestión"]
  DO --> SYS
  DC --> SYS
  PU --> SYS
  PD --> SYS
  PI --> SYS
  PR --> SYS
  PS --> SYS
  PN --> SYS
  CI --> SYS
  CR --> SYS
  CO --> SYS
  CS --> SYS
```

## Diagrama de componentes

```mermaid
flowchart TB
  subgraph Web["Proyecto web"]
    Ctrl["Controladores"]
    Views["Vistas Razor"]
    Auth["Identity y filtros"]
  end

  subgraph Modules["Módulos"]
    Ben["Beneficiarios"]
    Dup["Duplicados"]
    Stg["Staging"]
    Rev["Revalidación"]
    Not["Notificaciones"]
    Rep["Reportes"]
    Dig["Inscripción digital"]
  end

  Data["AppDbContext / UnitOfWork / Repository"]
  SQL[("SQL Server")]

  Views --> Ctrl
  Ctrl --> Auth
  Ctrl --> Modules
  Modules --> Data
  Data --> SQL
```

## Actividad: aprobación de una solicitud digital

```mermaid
flowchart TD
  A["Ciudadano presenta solicitud"] --> B["Genera OTP"]
  B --> C["Verifica OTP"]
  C --> D{"OTP válido"}
  D -->|No| E["Mostrar error"]
  D -->|Sí| F["Persistir solicitud"]
  F --> G["Personal municipal revisa"]
  G --> H{"Resultado"}
  H -->|Aprobar| I["Crear o vincular beneficiario"]
  H -->|Observar| J["Solicitar subsanación"]
  H -->|Rechazar| K["Registrar motivo"]
  I --> L["Registrar resolución y notificación"]
  J --> L
  K --> L
```

## Secuencia: consulta paginada de beneficiarios

```mermaid
sequenceDiagram
  participant U as Usuario
  participant C as BeneficiariosApiController
  participant S as BeneficiarioService
  participant DB as AppDbContext

  U->>C: GET /api/beneficiarios?page=...
  C->>C: Identificar rol y comité
  C->>S: Consultar y paginar
  S->>DB: Count y Select
  DB-->>S: Datos paginados
  S-->>C: DTO y metadatos
  C-->>U: JSON / X-Total-Count
```

## Secuencia: carga y aprobación de staging

```mermaid
sequenceDiagram
  participant P as Personal
  participant I as ImportarController
  participant S as StagingService
  participant DB as AppDbContext

  P->>I: Cargar CSV
  I->>S: Crear lote y validar filas
  S->>DB: Guardar lote y staging
  P->>I: Solicitar aprobación
  I->>S: Aprobar lote
  S->>DB: Transacción de consolidación
  DB-->>S: Resultado
  S-->>I: Resumen
  I-->>P: Estado del lote
```
