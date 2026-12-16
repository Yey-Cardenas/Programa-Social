# Matriz de pruebas

## Resumen ejecutivo de ejecución

| Proyecto | Resultado | Evidencia |
|---|---:|---|
| `Proyecto.Tests` | 93 superadas, 0 fallidas | Ejecución `dotnet test Proyecto.slnx --no-restore` |
| `Proyecto.E2ETests` | 1 fallida, 0 superadas | El servidor no respondió en `http://localhost:5288` |
| k6 | No ejecutado | `docs/rendimiento.md` indica que no se ejecutó por instrucción |

## Matriz

| Código | Módulo | Descripción | Datos/entrada | Resultado esperado | Resultado obtenido | Estado | Evidencia |
|---|---|---|---|---|---|---|---|
| UT-001 | Beneficiarios/API | Paginación y límite máximo | 10 y 200 registros | Tamaño máximo 200 y metadatos consistentes | Pasó | Superada | `BeneficiariosApiTests.cs` |
| UT-002 | Beneficiarios/API | Alcance por comité | Usuario DirigenteComite | Solo beneficiarios del comité | Pasó | Superada | `BeneficiariosApiTests.cs` |
| UT-003 | Beneficiarios/API | Número constante de consultas | 10 y 200 registros | Sin consultas dependientes del tamaño | Pasó | Superada | `BeneficiariosApiTests.cs` |
| UT-004 | Cuenta | Login y cambio de contraseña | Cuentas válidas/inválidas | Políticas de acceso respetadas | Pasó | Superada | `AccountControllerTests.cs` |
| UT-005 | Inscripción digital | Creación y seguimiento | DNI y datos válidos/observados | Solicitud persistida y consultable | Pasó | Superada | `InscripcionDigitalTests.cs` |
| UT-006 | Subsanación | Autorización por sesión activa | Sesión vigente o inválida | Solo sesión autorizada puede subsanar | Pasó | Superada | `InscripcionDigitalSubsanacionTests.cs` |
| UT-007 | Seguridad OTP | Generación y validación | Código válido, vencido o incorrecto | Solo código válido autoriza | Pasó | Superada | `InscripcionDigitalSeguridadTests.cs` |
| UT-008 | Portal ciudadano | Acceso y navegación | Solicitud y sesión ciudadana | Respuestas correctas según estado | Pasó | Superada | `PortalCiudadanoTests.cs` |
| UT-009 | PWA | Recursos offline | Manifest y service worker | Recursos disponibles y rutas configuradas | Pasó | Superada | `PwaResourceTests.cs` |
| UT-010 | Servicios de dominio | Reglas centrales | Duplicados, revalidación y staging | Reglas consistentes | Pasó | Superada | `DomainServicesTests.cs` |
| UT-011 | Beneficiarios/Vista | Validación de creación | Modelo válido/inválido | Respuesta y validación correctas | Pasó | Superada | `BeneficiarioCreateViewTests.cs` |
| UT-012 | Inicio | Acceso público | Ruta `/` | Respuesta correcta | Pasó | Superada | `HomeControllerTests.cs` |
| E2E-001 | Navegación | Carga y login con Playwright | `E2E_BASE_URL` o Localhost 5288 | Página principal y botón de login visibles | Falló por conexión rechazada | No superada | `Proyecto.E2ETests/UnitTest1.cs` |
| PRD-001 | Producción | Disponibilidad pública | URL Azure | Aplicación accesible y persistente | No verificable | Pendiente | Sin URL ni recurso configurado |
| PRD-002 | Base de datos | Conectividad remota | Cadena Azure SQL | Conexión y migraciones aplicadas | No verificable | Pendiente | Sin configuración verificable |

## Pruebas recomendadas

1. Levantar el servidor y ejecutar nuevamente Playwright.
2. Ejecutar k6 con un entorno autorizado.
3. Verificar migraciones en una base de integración o Azure.
4. Realizar pruebas de autorización con roles y comités.
5. Verificar HTTPS, cookies, sesión OTP y almacenamiento de documentos en producción.
