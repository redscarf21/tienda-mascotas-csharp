# Progreso

## Hecho

- 2026-12-03: repositorio y archivos iniciales creados.
- 2026-12-03: fase 0. Solución con tres proyectos y uno de pruebas. Compila sin advertencias y `dotnet test` corre vacío.
- 2026-12-03: fase 1. Esquema, datos de ejemplo e inicialización. 10 pruebas pasan.
- 2026-12-03: fase 2. Categorías y productos, con sus repositorios y servicios. 44 pruebas pasan.
- 2026-12-03: fase 3. Entradas, ajustes y menús de productos y stock. 54 pruebas pasan y los menús se recorrieron con entradas válidas e inválidas.
- 2026-12-03: fase 4. Ventas con transacción, vuelto y bloqueo de vencidos. 72 pruebas pasan, con dos casos de transacción deshecha.
- 2026-12-03: fase 5. Alertas y reporte del día con fecha inyectada. 79 pruebas pasan.
- 2026-12-03: fase 6. Cierre de caja. 88 pruebas pasan. También se probó una base dañada y el fin de la entrada.
- 2026-12-03: fase 7. README, modelo de datos y capturas. El README se siguió en un clon limpio: el programa abre y 88 pruebas pasan.
- 2026-12-03: Pull Requests 1 a 8 fusionados. `main` quedó en `086229a`, con 88 pruebas que pasan.
- 2026-12-03: la persona dueña ejecutó `dotnet test` (88 pruebas pasan) y encontró que dejar vacío el vencimiento cancelaba el alta. Corregido: vacío pregunta si el producto no vence y `x` cancela. Probado con entrada redirigida.
- 2026-12-03: Pull Requests 9 y 10 fusionados. La persona dueña recorrió el cierre de caja sin ventas y dio el proyecto por terminado.
- 2026-12-03: etiqueta `v1.0.0` en `d9e031d`.
- 2026-12-03: API, fase 0. Proyecto web conectado a `Core` y `Data`, con la ruta de la base configurable. 6 pruebas de la API y las 88 anteriores pasan. La consola no cambió.
- 2026-12-03: API, fase 1. Lista paginada y detalle de productos. 34 pruebas de la API y 94 de la tienda pasan, y detectan 21 alteraciones hechas a propósito.
- 2026-12-03: API, fase 2. Alta, edición, baja lógica y errores uniformes. 85 pruebas de la API y 94 de la tienda pasan. 26 alteraciones: una era código redundante y las demás se detectan.

- 2026-12-03: API, fase 3. Entradas, ajustes y ventas, con consulta de una venta y de las de un día. 161 pruebas de la API y 94 de la tienda pasan, incluidas diez rondas de dos ventas a la vez por la última unidad. 27 alteraciones: una sobrevivió y se reforzó su prueba.

- 2026-12-04: API, fase 4. Alertas, reporte del día y cierre de caja, comparados con los servicios de la consola sobre la misma base. 201 pruebas de la API y 94 de la tienda pasan. 24 alteraciones: una sobrevivió y se quitó el código repetido que la permitía.
- 2026-12-04: con la API real, el cierre devolvía la hora con fracciones de segundo y zona horaria. Ahora devuelve la fecha guardada, con una prueba que usa un reloj con esos datos.

## Pendiente

- API, fase 5: documentación OpenAPI con ejemplos.
- Probar en otro sistema operativo.

## Decisiones

- 2026-12-03: hacer el primer commit directo en `main`, porque un Pull Request necesita una rama base. El resto pasa por ramas.
- 2026-12-03: usar .NET 10, la versión LTS vigente.
- 2026-12-03: identificadores en inglés; tablas y columnas en español, como en el diseño de la base.
- 2026-12-03: espacio de nombres `TiendaMascotas.ConsoleApp`, porque `TiendaMascotas.Console` choca con `System.Console`.
- 2026-12-03: `Console` también referencia a `Data`, solo para armar los objetos en `Program.cs`. `Core` no referencia a nadie.
- 2026-12-03: usar `xunit` 2.9.3, que es la versión de la plantilla de .NET 10 y alcanza para el proyecto.
- 2026-12-03: las fechas de los datos de ejemplo se calculan desde `@hoy`, para que las alertas tengan casos sin importar cuándo se cree la base.
- 2026-12-03: los scripts SQL van incrustados en la DLL de `Data`, para no depender de la carpeta de ejecución.
- 2026-12-03: un producto nuevo empieza con stock 0 y el stock entra como movimiento, para que el historial siempre cuadre.
- 2026-12-03: los códigos se guardan en mayúsculas, para que `ali-001` y `ALI-001` sean el mismo.
- 2026-12-03: agregar un menú de categorías dentro de Productos, porque la ficha pide su CRUD y no le daba pantalla.
- 2026-12-03: `--debug` muestra el detalle técnico de un error; sin esa opción solo hay un mensaje corto.
- 2026-12-03: la base `tienda.db` se crea en la carpeta desde donde se ejecuta el programa.
- 2026-12-03: comprobar stock, vigencia y estado dos veces: al agregar al carrito, para avisar pronto, y dentro de la transacción, que es la que decide.
- 2026-12-03: el reporte filtra por un rango de `fecha_hora` y no con `date(fecha_hora)`, para aprovechar el índice.
- 2026-12-03: el cierre asigna `cierre_id` solo a las ventas en efectivo, que son las que suma el efectivo esperado.
- 2026-12-03: las capturas muestran la salida real del programa y de las pruebas, pasada a imagen con Edge.
- 2026-12-03: preguntar siempre si un producto sin fecha no vence, y no solo en Alimento, porque esa categoría se puede renombrar.
- 2026-12-03: API en la misma solución, para reutilizar `Core` y `Data`.
- 2026-12-03: en la API, clases en inglés y rutas y JSON en español.
- 2026-12-03: la API usa su propia base, `tienda-api.db`, y no la de la consola.
- 2026-12-03: crear las pruebas de la API desde la fase 0, para probar cada fase.
- 2026-12-03: un producto inactivo en una venta responderá `409`; `404` queda para el que no existe.
- 2026-12-03: la API solo acepta los hosts `localhost` y `127.0.0.1`, porque no tiene autenticación.
- 2026-12-03: paginar en SQL dentro de una transacción de lectura, para que el total corresponda a la página.
- 2026-12-03: distinguir en `Core` lo que no existe y los conflictos, para responder `404` o `409` sin mirar el texto del error.
- 2026-12-03: leer los importes con el texto tal como llega, para rechazar `12.505` en lugar de redondearlo.
- 2026-12-03: la API espera 5 segundos si la base está ocupada y después responde `503`.
- 2026-12-03: en entradas y ajustes, un producto inactivo responde `404`, igual que al editarlo. En una venta responde `409`.
- 2026-12-03: vencido, sin stock y stock negativo pasan a ser conflictos en `Core`, y la API responde `409`.
- 2026-12-03: una venta admite hasta 100 ítems, para limitar el trabajo por petición.
- 2026-12-03: el día se filtra hasta su último segundo y no hasta el día siguiente, para que `9999-12-31` no falle.
- 2026-12-04: `dias` en las alertas va de 0 a 365, con 30 por defecto, como en la consola.
- 2026-12-04: el reporte sin fecha es el de hoy.
- 2026-12-04: el cierre responde `201` sin `Location`, porque no hay una ruta para consultar un cierre.
