# Progreso

## Hecho

- 2026-12-03: repositorio y archivos iniciales creados.
- 2026-12-03: fase 0. Solución con tres proyectos y uno de pruebas. Compila sin advertencias y `dotnet test` corre vacío.
- 2026-12-03: fase 1. Esquema, datos de ejemplo e inicialización. 10 pruebas pasan.

## Pendiente

- Fases 2 a 7.

## Decisiones

- 2026-12-03: hacer el primer commit directo en `main`, porque un Pull Request necesita una rama base. El resto pasa por ramas.
- 2026-12-03: usar .NET 10, la versión LTS vigente.
- 2026-12-03: identificadores en inglés; tablas y columnas en español, como en el diseño de la base.
- 2026-12-03: espacio de nombres `TiendaMascotas.ConsoleApp`, porque `TiendaMascotas.Console` choca con `System.Console`.
- 2026-12-03: `Console` también referencia a `Data`, solo para armar los objetos en `Program.cs`. `Core` no referencia a nadie.
- 2026-12-03: usar `xunit` 2.9.3, que es la versión de la plantilla de .NET 10 y alcanza para el proyecto.
- 2026-12-03: las fechas de los datos de ejemplo se calculan desde `@hoy`, para que las alertas tengan casos sin importar cuándo se cree la base.
- 2026-12-03: los scripts SQL van incrustados en la DLL de `Data`, para no depender de la carpeta de ejecución.
