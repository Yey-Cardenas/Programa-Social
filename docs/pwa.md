# PWA y registro offline

La aplicación ofrece un manifiesto, iconos Lake y un service worker con cachés versionadas.
Los recursos estáticos se actualizan desde la red primero y usan la caché como respaldo.
Las navegaciones también son network-first; la única vista autenticada que se conserva es
`/Beneficiarios/Create`, para permitir abrir el formulario sin conexión. El resto de páginas,
las respuestas de la API y los datos de beneficiarios, alertas, comités y cuentas no se guardan
en Cache Storage.

El registro offline conserva en IndexedDB solo DNI, nombres, apellidos, dirección y comité.
Cada elemento tiene un UUID local estable y se envía en `Idempotency-Key`; el servidor persiste
la asociación con el usuario y el beneficiario para devolver el mismo resultado ante un reenvío.
Un DNI duplicado queda en estado **Requiere revisión** y no se elimina hasta que se descarte.
La sesión expirada conserva la cola hasta que la persona vuelva a iniciar sesión. Cerrar sesión
vacía la cola local y la caché dinámica.

Como el servidor persiste la clave idempotente por usuario, se generó la migración
`PwaRegistroOfflineIdempotente`; no se ha aplicado a la base de datos.

La sincronización se inicia al abrir una página, al recuperar conexión, al volver a primer plano
o al pulsar **Sincronizar ahora**. Cada ejecución procesa como máximo 50 elementos y no utiliza
Background Sync como requisito. La pantalla **Pendientes de sincronizar** permite revisar y
descartar elementos.

## Validación

- `dotnet build Proyecto.slnx`.
- `dotnet test Proyecto.slnx`, incluidas pruebas de entrega y MIME para `sw.js`,
  `manifest.webmanifest` y `offline.html`, además de sesión, duplicados e idempotencia de
  `POST /api/beneficiarios`.
- Revisar el registro con conexión desactivada y sincronizar al recuperar la red desde un
  navegador compatible.

Las pruebas xUnit verifican el servidor y la entrega de recursos; no automatizan el ciclo real de
desconexión de un navegador móvil. Service workers e instalación PWA requieren HTTPS, salvo
`localhost`. En iOS/Safari la instalación se realiza manualmente con **Compartir → Añadir a
pantalla de inicio**; iOS no necesita ni utiliza Background Sync para esta cola. Si el navegador
no ofrece service workers o IndexedDB, el registro tradicional sigue disponible y se desactiva
el modo offline.
