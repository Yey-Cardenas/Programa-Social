# Guía de Demostración
## Sistema de Gestión de Programas Sociales — Municipalidad Provincial de Huamanga

---

## A. Requisitos previos

### Herramientas necesarias
| Herramienta | Versión mínima | Notas |
|---|---|---|
| .NET SDK | 10.0 | `dotnet --version` debe mostrar 10.x |
| SQL Server LocalDB | 17.x o 19.x | Incluido con Visual Studio o instalable por separado |
| Navegador web | Cualquier moderno | Chrome, Edge, Firefox |

### Verificar LocalDB
```powershell
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB   # Si no está en ejecución
```

### Configuración de entorno

La aplicación usa `appsettings.Development.json` automáticamente en modo desarrollo. No se requieren variables de entorno adicionales para la demostración.

**Ruta de documentos:** los archivos adjuntos se almacenan en `C:\ProgramaSocialDocs\`. El directorio se crea automáticamente al subir el primer documento.

**Clave OTP:** en modo desarrollo la clave HMAC usa el valor placeholder de `appsettings.json`. Para producción debe reemplazarse con una variable de entorno.

### Iniciar el sistema

```powershell
# Desde la raíz del repositorio
cd "c:\Programa Social\Proyecto"
dotnet run
```

La aplicación arranca en **http://localhost:5288** (el puerto puede variar; el log del arranque indica el puerto exacto).

> **Primera ejecución:** el seeder crea automáticamente comités, programas, 1000 beneficiarios ficticios y los datos de demostración del módulo de inscripción digital. Puede tardar hasta 30 segundos.

---

## B. Usuarios de demostración

Todos los usuarios usan credenciales de desarrollo. **No usar en producción.**

### Personal municipal (PersonalSubGerencia)
| Campo | Valor |
|---|---|
| Usuario | `personal.prueba` |
| Contraseña | `Personal123!` |
| Rol | PersonalSubGerencia |
| Acceso | Todos los módulos |

### Dirigentes de comité (DirigenteComite)
| Usuario | Contraseña | Comité |
|---|---|---|
| `dirigente1` | `Dirigente123!` | Comité 1 |
| `dirigente2` | `Dirigente123!` | Comité 2 |
| `dirigente3` | `Dirigente123!` | Comité 3 |

### Ciudadanos ficticios para demostración

Los ciudadanos no tienen cuenta de usuario — se identifican mediante DNI + OTP en el portal público.

| DNI ficticio | Nombre | Estado de solicitud | Uso en demo |
|---|---|---|---|
| `90000001` | Lucía Quispe Palomino | Inscripción Presentada | Mostrar solicitud recién presentada |
| `90000002` | Rosa Huamán Sulca | Inscripción Observada | Mostrar observación y flujo de subsanación |
| `90000003` | Carmen Oré Huaytalla | Inscripción Subsanada | Mostrar solicitud lista para aprobar |
| `90000004` | Julia Ayala Rojas | Inscripción Aprobada → en padrón | Mostrar resultado de aprobación |
| `90000005` | Elena Cárdenas Yucra | Inscripción Rechazada | Mostrar rechazo con motivo |
| `90000006` | Ana Pillaca Llamocca | Revalidación Presentada | Mostrar solicitud de revalidación |
| `90000007` | Teresa Pariona Sulca | Revalidación Observada | Mostrar observación de revalidación |
| `90000008` | Noemí Chuchón Ochoa | Beneficiaria activa (sin solicitud) | Usar con "Simular vencimiento" |

> **Importante:** estos DNI son ficticios (serie 90xxxxxx reservada para pruebas). No corresponden a personas reales.

---

## C. Guion paso a paso

### ESCENARIO 1 — Portal ciudadano: nueva inscripción

1. Abrir `http://localhost:5288/Inscripcion`
2. Ingresar DNI **`90000001`** y hacer clic en **Continuar**
3. Se muestra la pantalla de verificación OTP
   - **En desarrollo:** el código de 6 dígitos aparece en un recuadro azul en la misma pantalla
   - En producción llegaría por SMS/WhatsApp
4. Copiar el código y pegarlo en el campo → hacer clic en **Verificar**
5. Se muestra el menú de trámites (Nueva inscripción / Revalidación / Mis solicitudes)
6. Hacer clic en **Mis solicitudes** → se muestra la solicitud ya existente en estado **Presentada**
7. Hacer clic en **Ver estado** → muestra el número de seguimiento y la fecha

**Resultado esperado:** el ciudadano ve su solicitud activa con estado "Presentada".

---

### ESCENARIO 2 — Portal ciudadano: observación y subsanación

1. En el portal, ingresar DNI **`90000002`** (Rosa Huamán Sulca)
2. Verificar OTP → ir a **Mis solicitudes**
3. Se muestra la solicitud con estado **Observada** y el motivo: *"Documentos de identidad ilegibles..."*
4. El botón **Subsanar** aparece junto a esa solicitud
5. Hacer clic en **Subsanar** → se muestra el formulario de subsanación con el motivo de observación
6. Adjuntar un PDF o imagen de prueba → hacer clic en **Completar subsanación**
7. La solicitud cambia a estado **Subsanada**

**Resultado esperado:** la solicitud pasa de "Observada" a "Subsanada" y el ciudadano puede seguir el estado.

---

### ESCENARIO 3 — Panel municipal: bandeja y aprobación

1. Iniciar sesión con `personal.prueba` / `Personal123!`
2. Ir a la pestaña **Solicitudes** (en la barra de navegación superior)
3. Verificar que se muestran solicitudes en diferentes estados
4. Usar el filtro **Estado → Subsanada** → aparece la solicitud de Carmen Oré (90000003)
5. Hacer clic en **Ver** → muestra el detalle completo con datos, documentos y bitácora
6. Hacer clic en **Aprobar inscripción** → confirmar el diálogo
7. La solicitud desaparece de la bandeja activa y el beneficiario aparece en el padrón

**Verificar en el padrón:**
- Ir a **Beneficiarios** → buscar DNI `90000003`
- El beneficiario aparece como activo en el padrón

**Resultado esperado:** beneficiario creado mediante `BeneficiarioService.RegistrarAsync`, con historial de auditoría registrado.

---

### ESCENARIO 4 — Panel municipal: observar y rechazar

1. En la bandeja de solicitudes, filtrar por **Estado → Presentada**
2. Seleccionar la solicitud de Lucía Quispe (90000001)
3. Hacer clic en **Ver** → muestra el detalle
4. En el panel derecho, escribir un motivo en el campo **Observar solicitud** → hacer clic en **Observar**
5. La solicitud cambia a estado **Observada** en la bandeja
6. Alternativamente, seleccionar otra solicitud y hacer clic en **Rechazar** con un motivo

**Resultado esperado:** cambio de estado registrado con motivo y entrada en la bitácora visible en el detalle.

---

### ESCENARIO 5 — Evaluación documental

1. Abrir el detalle de cualquier solicitud con documentos adjuntos
2. Se muestran los documentos con estado **Cargado** y botones **Aceptar** / **Rechazar**
3. Hacer clic en **Aceptar** → el badge cambia a verde "Aceptado"
4. Hacer clic en **Rechazar** en otro documento → el badge cambia a rojo "Rechazado"
5. El ciudadano, al ver sus solicitudes, verá el documento marcado como rechazado

**Resultado esperado:** cambio de estado por documento, independiente del estado de la solicitud.

---

### ESCENARIO 6 — Revalidación digital (requiere simulación de vencimiento)

1. Iniciar sesión como `personal.prueba`
2. Ir a la pestaña **Revalidación**
3. Localizar a Noemí Chuchón (DNI `90000008`) en la lista de beneficiarios activos
4. Marcar la casilla junto a su nombre y hacer clic en **Simular vencimiento**
   > ⚠️ Este botón solo aparece en modo desarrollo
5. El beneficiario ahora tiene un ciclo de revalidación vencido
6. Ir al portal ciudadano (`/Inscripcion`), ingresar DNI `90000008`, verificar OTP
7. Seleccionar **Revalidación** en el menú → aparece el beneficiario identificado con sus datos actuales
8. Completar el formulario y adjuntar documento → **Presentar solicitud**
9. Volver al panel municipal → **Solicitudes** → la revalidación aparece como Presentada
10. Abrir el detalle → hacer clic en **Aprobar revalidación**
11. El sistema llama a `RevalidacionService.RevalidarAsync` → ciclo marcado como Completo

**Resultado esperado:** `RevalidacionBeneficiario.Estado = Completa`, notificaciones activas desvinculadas.

---

### ESCENARIO 7 — Consulta del padrón y reportes

1. Ir a **Beneficiarios** → buscar por DNI `90000003` o `90000004` → mostrar el beneficiario en el padrón
2. Hacer clic en el nombre → ver **Historial** de cambios con la operación de alta registrada
3. Ir a **Cobertura** → mostrar el resumen por comité y programa
4. Hacer clic en **Exportar CSV** → descargar el reporte

---

## D. Casos de demostración resumidos

| Caso | DNI | Acción | Resultado esperado |
|---|---|---|---|
| Inscripción aprobada | `90000003` | Personal aprueba solicitud subsanada | Beneficiario en padrón |
| Solicitud observada | `90000002` | Ciudadano ve observación y subsana | Estado → Subsanada |
| Solicitud rechazada | `90000005` | Personal muestra solicitud rechazada | Motivo visible en detalle |
| Evaluación documental | Cualquiera con docs | Personal acepta/rechaza documentos | Badge de estado por documento |
| Revalidación aprobada | `90000008` | Simular vencimiento → aprobar | Ciclo completado en padrón |
| Padrón y reportes | — | Personal consulta cobertura y exporta | CSV descargado |

---

## E. Resultados esperados por operación

| Operación | Resultado en base de datos | Resultado en interfaz |
|---|---|---|
| Presentar inscripción | `SolicitudesInscripcion` Estado=Presentada | Número de seguimiento mostrado |
| Observar solicitud | Estado=Observada, `BitacoraInscripcionDigital` +1 | Alerta visible para ciudadano |
| Subsanar | Estado=Subsanada, +2 entradas en bitácora | Botón "Subsanar" desaparece |
| Aprobar inscripción | `Beneficiarios` +1, `HistorialCambios` +1, Estado=Aprobada | Mensaje "Solicitud aprobada" |
| Rechazar solicitud | Estado=Rechazada, motivo almacenado | Visible en detalle y seguimiento |
| Aprobar revalidación | `RevalidacionBeneficiario.Estado=Completa` | Mensaje en bandeja municipal |
| Aceptar documento | `DocumentosAdjuntos.Estado=Aceptado` | Badge verde en vista |
| Rechazar documento | `DocumentosAdjuntos.Estado=Rechazado` | Badge rojo; ciudadano puede reemplazar |

---

## F. Limitaciones conocidas

1. **OTP en desarrollo:** el código aparece en pantalla. En producción llega por SMS/WhatsApp (requiere implementar `INotificador` real con proveedor externo).

2. **Revalidación — simulación necesaria:** los beneficiarios del seeder se crean con fecha de alta reciente. Para demostrar la aprobación de una revalidación, es necesario usar el botón **"Simular vencimiento"** en `/Revalidacion`. Este botón solo existe en modo Development.

3. **SesionCiudadanaToken:** el campo existe en las entidades de solicitud pero ya no se usa para autorización. Puede eliminarse en una futura migración previo acuerdo con el área municipal (decisión CF-07 pendiente).

4. **Comité requerido para aprobación:** si una solicitud de inscripción se presenta sin comité seleccionado, la aprobación muestra un mensaje de error pidiendo asignar comité. El personal debe editar la solicitud u observarla para que el ciudadano corrija este dato.

5. **Producción — pendientes de configurar antes del despliegue:**
   - `Otp:ClaveSecreta` → variable de entorno / Azure Key Vault (CF pendiente PROD-01)
   - `Documentos:RutaBase` → ruta protegida del servidor (CF pendiente PROD-02)
   - HTTPS forzado para cookie segura (CF pendiente PROD-03)

---

## Inicio rápido para la demostración

```powershell
# 1. Verificar LocalDB
sqllocaldb start MSSQLLocalDB

# 2. Iniciar la aplicación
cd "c:\Programa Social\Proyecto"
dotnet run

# 3. Abrir el navegador en:
#    Portal ciudadano: http://localhost:5288/Inscripcion
#    Panel municipal:  http://localhost:5288/Account/Login
```
