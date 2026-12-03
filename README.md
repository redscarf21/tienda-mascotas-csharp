# Tienda de mascotas

A console application to manage the inventory and sales of a fictional pet shop.
Built with C#, .NET 10 and SQLite, with hand-written SQL and automated tests.
This is a student project and is not meant for commercial use.

## Qué es

Aplicación de consola para una tienda de mascotas ficticia. Controla productos, stock, ventas, vencimientos y caja. La hice para practicar C# por capas y SQL en un caso donde los datos tienen que cuadrar: si una venta falla, no debe quedar a medias.

La tienda, las marcas y los datos son inventados.

## Funcionalidades

- Productos y categorías: crear, editar, buscar y desactivar productos.
- Entradas de stock y ajustes con motivo obligatorio. Todo cambio queda en un historial.
- Ventas con carrito, tres métodos de pago y cálculo del vuelto.
- Bloqueo de la venta de productos vencidos. Si vence hoy, todavía se vende.
- Alertas de stock bajo y de productos vencidos o que vencen en los próximos 30 días.
- Reporte del día: total, ventas por método de pago y cinco productos más vendidos.
- Cierre de caja con efectivo esperado, contado y diferencia.

## Capturas

Menú principal:

![Menú principal](docs/capturas/menu.png)

Venta con vuelto:

![Venta con vuelto](docs/capturas/venta.png)

Alertas de vencimiento:

![Alertas de vencimiento](docs/capturas/alertas.png)

Cierre de caja:

![Cierre de caja](docs/capturas/cierre.png)

Pruebas:

![Resultado de las pruebas](docs/capturas/pruebas.png)

## Cómo ejecutar

Necesitas el SDK de .NET 10. No hace falta instalar SQLite.

```
git clone https://github.com/redscarf21/tienda-mascotas-csharp.git
cd tienda-mascotas-csharp
dotnet run --project src/TiendaMascotas.Console
```

La primera vez se crea `tienda.db` en la carpeta actual, con datos de ejemplo. Para empezar de nuevo, borra ese archivo.

Para ver el detalle técnico de un error:

```
dotnet run --project src/TiendaMascotas.Console -- --debug
```

Para correr las pruebas:

```
dotnet test
```

## Tecnologías

- C# y .NET 10
- SQLite con ADO.NET (`Microsoft.Data.Sqlite`)
- xUnit

## Capas

```mermaid
flowchart LR
    Console --> Core
    Data --> Core
    Console -. solo en Program.cs .-> Data
```

- `Core`: modelos, reglas de negocio e interfaces. No depende de las otras capas.
- `Data`: repositorios con SQL que implementan las interfaces de `Core`.
- `Console`: menús y lectura de datos. `Program.cs` arma los objetos.

El modelo de la base está en [docs/modelo-datos.md](docs/modelo-datos.md).

## Decisiones

- **SQLite:** la base es un archivo y cualquiera puede clonar y ejecutar sin instalar un servidor.
- **ADO.NET sin Entity Framework:** quería escribir y entender cada consulta.
- **Dinero en céntimos:** los enteros evitan errores de redondeo.
- **Reloj inyectado:** las pruebas de vencimientos usan una fecha fija.
- **Transacciones:** la venta, el stock y el cierre se guardan completos o no se guardan.

## Limitaciones

- Cada producto tiene una sola fecha de vencimiento; no hay lotes.
- Un producto desactivado no se puede reactivar desde los menús.
- Un producto vencido solo sale del stock con un ajuste.
- La búsqueda distingue mayúsculas en letras con tilde y en la ñ.
- No hay usuarios, devoluciones ni anulación de ventas.
- Solo la probé en Windows.

## Mejoras futuras

- Exportar reportes a CSV.
- Lotes con su propia fecha de vencimiento.
- Ejecutar las pruebas con GitHub Actions.
