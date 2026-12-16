# Pendientes y mejoras

## Pendientes críticos

1. Configurar `Otp:ClaveSecreta` en el entorno de producción.
2. Confirmar si el sistema está desplegado y proporcionar URL, recursos y evidencia.
3. Levantar la aplicación y ejecutar nuevamente las pruebas E2E.
4. Confirmar credenciales y operación real de Telesign.
5. Definir persistencia segura de documentos.

## Pendientes altos

- Ejecutar pruebas k6.
- Verificar migraciones en una base de integración o Azure.
- Configurar HTTPS, certificados y redirección.
- Configurar secretos y políticas de acceso SQL.
- Revisar que todos los endpoints estén protegidos por autorización adecuada.
- Incorporar monitoreo y registro centralizado.
- Crear estrategia de copias de seguridad y restauración.

## Mejoras funcionales

- Completar exportaciones Excel/PDF si forman parte de la aceptación.
- Completar integración cartográfica si se requiere por alcance real.
- Integrar proveedor SMS real con resultados persistidos.
- Añadir health checks y página de estado.
- Incorporar pruebas E2E reproducibles con base de datos controlada.
- Mejorar gestión de archivos ciudadanos.

## Mejoras técnicas

- Eliminar archivos `.backup_*` y documentación obsoleta.
- Consolidar una única cadena de configuración para entornos.
- Crear perfil de publicación y pipeline CI/CD.
- Añadir tests de integración con contenedor o LocalDB.
- Verificar índices con planes reales.
- Evaluar caché distribuida si se agregan varias instancias.
- Separar scripts SQL manuales de migraciones EF.

## Mejoras de seguridad

- Usar Azure Key Vault o secretos equivalentes.
- Aplicar identidad administrada.
- Cifrar y controlar el acceso a documentos.
- Definir retención y purga de datos personales.
- Revisar protección contra automatización de OTP.
- Habilitar auditoría centralizada y alertas de acceso.
- Documentar roles y permisos por endpoint.

## Mejoras académicas y documentales

- Completar portada institucional y datos del asesor.
- Incorporar capturas reales de interfaz.
- Incorporar evidencias de Azure.
- Vincular resultados de pruebas con fecha y entorno.
- Añadir referencias académicas verificadas.
- Mantener la documentación sincronizada con la versión actual .NET 10.
