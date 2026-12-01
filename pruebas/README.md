# Pruebas de carga y calidad

Estas pruebas ejercitan la aplicación MVC y la API de beneficiarios en un entorno local. No son una prueba de capacidad de producción.

## Requisitos

- k6 instalado y disponible como `k6` en la terminal.
- La aplicación iniciada localmente en Development y accesible en `http://localhost:5288` (o la URL indicada en `BASE_URL`).
- La base de datos configurada por el proyecto es SQL Server LocalDB. En Development, el seeder crea usuarios de prueba, comités, un programa y 1.000 beneficiarios por defecto.
- Un usuario con acceso a la API. Para las pruebas de comité de Postman, usa un dirigente asociado al `comiteId` configurado.

La aplicación y k6 se ejecutan en la misma máquina, por lo que la latencia observada no representa una red real. LocalDB, los datos de Development y la ejecución local no son un entorno de producción.

## Variables de entorno

El inicio de sesión k6 obtiene las credenciales exclusivamente del entorno; no las escribas en los scripts:

| Variable | Uso | Valor predeterminado |
| --- | --- | --- |
| `USUARIO` | Usuario MVC para el login | Sin valor; obligatorio |
| `CLAVE` | Contraseña MVC para el login | Sin valor; obligatorio |
| `BASE_URL` | URL base de la aplicación | `http://localhost:5288` |
| `VUS` | Usuarios virtuales de lectura | `10` |
| `DURACION` | Tiempo a carga constante después de la subida | `1m` |
| `DNI_MIN`, `DNI_MAX` | Rango inclusivo de DNI consultados | `10000001`, `10001000` |
| `ID_MIN`, `ID_MAX` | Rango inclusivo de identificadores consultados | `1`, `1000` |
| `COMITE_ID` | Comité usado al crear registros de carga | `1` |
| `PROGRAMA_ID` | Programa usado al crear registros de carga | `1` |
| `DNI_OFFSET` | Desplazamiento opcional para elegir otro rango de DNI de escritura | Aleatorio por ejecución |

Ejemplo en PowerShell:

```powershell
$env:BASE_URL = 'http://localhost:5288'
$env:USUARIO = 'usuario-local'
$env:CLAVE = 'contraseña-local'
```

No guardes credenciales ni cookies en el repositorio ni en capturas.

## Scripts k6

Ejecuta desde la raíz del repositorio:

```powershell
k6 run pruebas/k6/carga-lectura.js
k6 run pruebas/k6/escritura.js
k6 run pruebas/k6/login.js
```

- **`carga-lectura.js`** inicia sesión una sola vez en `setup()` y comparte la cookie de autenticación con los VUs. Sube hasta `VUS` en 20 segundos, mantiene ese nivel durante `DURACION` y baja en 20 segundos. Cada usuario espera aleatoriamente entre 1 y 3 segundos entre peticiones: 75 % consultas por DNI, 20 % por ID y 5 % lista completa. Comprueba HTTP 200 y que la consulta por DNI incluya el valor solicitado. Los thresholds filtrados a peticiones API son `http_req_failed < 1 %` y `http_req_duration p(95) < 500 ms`; no abortan la ejecución anticipadamente.
- **`escritura.js`** ejecuta como máximo 50 iteraciones compartidas entre 5 VUs. Cada iteración crea un beneficiario con DNI desde `60000000` (más el desplazamiento de ejecución, VU e iteración), y repite el POST para comprobar HTTP 409. Los registros creados permanecen en LocalDB; no se eliminan automáticamente. Usa un `DNI_OFFSET` distinto si necesitas evitar un rango ya utilizado.
- **`login.js`** ejecuta 20 VUs durante 30 segundos y repite el login MVC completo (GET de formulario, extracción antifalsificación, POST y cookie). Mide el costo de autenticación por separado. Sus thresholds informativos son error menor al 5 % y p95 menor a 2.000 ms.

Las mediciones de lectura incluyen peticiones API autenticadas y excluyen el hashing repetido de contraseñas: el login se realiza una vez en `setup()`. No ejecutes estas pruebas contra producción.

## Postman

Importa `postman/Programas-Sociales.postman_collection.json` y `postman/Programas-Sociales.postman_environment.json`. Selecciona el entorno **Programas Sociales - Local**.

1. Inicia sesión en la aplicación con un dirigente asociado al `comiteId` configurado.
2. En las herramientas del navegador (F12), abre **Network**, selecciona una petición autenticada y copia el valor de su encabezado `Cookie`.
3. Pega el valor en `cookie` dentro del entorno local de Postman. La cookie está vacía en el archivo versionado; **nunca guardes ni subas a Git una cookie**. Si exportas un entorno con datos locales, guárdalo con sufijo `.local.json` (ignorado por Git).
4. Ajusta `comiteId`, `comiteAjenoId`, `programaId` y los DNI si los IDs de tu LocalDB son distintos.
5. Ejecuta primero **Flujo - Crear, editar e inactivar**, en ese orden. El alta genera `testDni` y guarda `beneficiaryId` para la consulta, edición e inactivación.
6. Ejecuta **Casos de respuesta** para listar, consultar, comprobar DNI inválido o duplicado, y validar respuestas de no autenticado, comité fuera del alcance y recursos inexistentes.

La colección verifica códigos HTTP, Content-Type y campos del cuerpo para respuestas con datos; también valida errores de modelo, el mensaje del conflicto y el cuerpo vacío de las respuestas 204.
