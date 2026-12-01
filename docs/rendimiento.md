# Rendimiento de la API de beneficiarios

## Medición antes y después

| Estado | Datos y carga | Mediana | p95 |
|---|---|---:|---:|
| Antes | k6, 1 000 registros, 50–200 usuarios | 8–22 ms | 2,7–5,5 s |
| Después | No medido en esta entrega | — | — |

No se ejecutó k6 por instrucción. Por ello, no se atribuyen cifras posteriores
ni se afirma que se haya alcanzado un umbral de latencia. El script de lectura
ahora separa los p95 de `dni`, `id` y `lista`, con umbral individual de 500 ms.

## Causas y cambios

- La lista anterior cargaba el conjunto completo de beneficiarios y mapeaba en
  memoria. Ahora hace `COUNT(*)` más una página proyectada, ordenada por `Id`;
  el número de consultas permanece fijo (dos) al pasar de 10 a 200 filas.
- Los tres GET proyectan al DTO con `Select` y `AsNoTracking`; las rutas por
  DNI e Id hacen una consulta cada una. La proyección no carga colecciones ni
  ejecuta consultas por fila.
- La autorización usa los roles de Identity y `comite_id`, `activo` y
  `debe_cambiar_contrasena` emitidos como claims al iniciar sesión. Se conserva
  la validación de sello de seguridad predeterminada de Identity.
- Se habilitó el pool de `DbContext`, pool de conexiones SQL Server de 10 a 200,
  compresión Brotli/Gzip para JSON y niveles de log `Warning` para ASP.NET Core
  y EF Core en Development.
- La caché solo guarda catálogos de comités/programas por 5 minutos y reportes
  agregados de cobertura por alcance de comité por 30 segundos. Las escrituras
  de beneficiarios, importaciones y comités invalidan las entradas. Se retiró
  la caché por DNI; no se cachean beneficiarios ni respuestas personales.

## SQL de lectura

SQL generado por EF para la lista de personal (capturado en la prueba xUnit;
`ProgramaId` permanece `NULL` para preservar la respuesta anterior):

```sql
SELECT COUNT(*)
FROM [Beneficiarios] AS [b];

SELECT [b].[Id], [b].[Dni], [b].[Nombres], [b].[Apellidos],
       [b].[Direccion], [b].[ComiteId], NULL AS [ProgramaId], [b].[Activo]
FROM [Beneficiarios] AS [b]
ORDER BY [b].[Id]
OFFSET @p ROWS FETCH NEXT @p0 ROWS ONLY
```

Para un dirigente, ambas sentencias añaden `WHERE [b].[ComiteId] = @__comiteId_0`.
SQL generado para DNI:

```sql
SELECT TOP(1) [b].[Id], [b].[Dni], [b].[Nombres], [b].[Apellidos],
       [b].[Direccion], [b].[ComiteId], NULL AS [ProgramaId], [b].[Activo]
FROM [Beneficiarios] AS [b]
WHERE [b].[Dni] = @dni
```

Para un dirigente, el filtro directo de comité se agrega al `WHERE`. La consulta
por Id generada es:

```sql
SELECT TOP(1) [b].[Id], [b].[Dni], [b].[Nombres], [b].[Apellidos],
       [b].[Direccion], [b].[ComiteId], NULL AS [ProgramaId], [b].[Activo]
FROM [Beneficiarios] AS [b]
WHERE [b].[Id] = @id
```

En las dos consultas puntuales de un dirigente, EF agrega
`AND [b].[ComiteId] = @__comiteId_0`. No se aplican funciones a `Dni` ni
conversiones a texto. Cada consulta puntual genera una sola sentencia.

## Índices revisados en SQL Server

Consulta ejecutada en LocalDB sobre `sys.indexes`, `sys.index_columns` y
`sys.columns` para `dbo.Beneficiarios`:

| Índice | Columnas clave | Único | Filtro |
|---|---|---:|---|
| `PK_Beneficiarios` | `Id` | Sí | — |
| `IX_Beneficiarios_ComiteId` | `ComiteId` | No | — |
| `IX_Beneficiarios_Dni` | `Dni` | Sí | `[Activo] = 1` |

No hay un índice independiente de `Activo`. El plan estimado de SQL Server para
la consulta de DNI que conserva el comportamiento actual (también encuentra
inactivos) fue `Clustered Index Scan` sobre `PK_Beneficiarios`; el plan para
Id fue `Clustered Index Seek` sobre la clave primaria. El índice de DNI está
filtrado a activos, así que no puede servir por sí solo para la consulta actual
sin excluir beneficiarios inactivos. Añadir un índice no filtrado y verificar
un `Index Seek` exige un cambio de esquema; no se creó ni aplicó una migración
porque esta tarea prohíbe tocar migraciones.

## Pruebas y restricciones de ejecución

Las pruebas xUnit añadidas verifican el tamaño de página, `X-Total-Count`, el
límite de 200, el alcance por comité, la ausencia de escrituras durante GET y
un número constante de consultas con 10 y 200 registros. `pruebas/beneficiarios-api.http`
incluye ejemplos para la lista paginada y las búsquedas puntuales. La prueba
k6 de escritura acepta 201/409 y limita a cinco los errores impresos, sin
registrar cabeceras ni cookies.

No se modificaron `DevelopmentDataSeeder` ni migraciones, y no se ejecutaron
`dotnet run` ni k6.
