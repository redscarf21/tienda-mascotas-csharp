# Modelo de datos

```mermaid
erDiagram
    categorias ||--o{ productos : tiene
    productos ||--o{ detalle_venta : aparece_en
    productos ||--o{ movimientos_stock : registra
    ventas ||--|{ detalle_venta : contiene
    ventas ||--o{ movimientos_stock : genera
    cierres_caja |o--o{ ventas : agrupa

    categorias {
        INTEGER id PK
        TEXT nombre UK
    }
    productos {
        INTEGER id PK
        TEXT codigo UK
        TEXT nombre
        TEXT presentacion
        INTEGER categoria_id FK
        INTEGER precio_centimos
        INTEGER stock
        INTEGER stock_minimo
        TEXT fecha_vencimiento
        INTEGER activo
    }
    ventas {
        INTEGER id PK
        TEXT fecha_hora
        TEXT metodo_pago
        INTEGER total_centimos
        INTEGER monto_recibido_centimos
        INTEGER cierre_id FK
    }
    detalle_venta {
        INTEGER id PK
        INTEGER venta_id FK
        INTEGER producto_id FK
        INTEGER cantidad
        INTEGER precio_unitario_centimos
    }
    movimientos_stock {
        INTEGER id PK
        INTEGER producto_id FK
        TEXT tipo
        INTEGER cantidad
        TEXT fecha_hora
        TEXT motivo
        INTEGER venta_id FK
    }
    cierres_caja {
        INTEGER id PK
        TEXT fecha_hora
        INTEGER efectivo_inicial_centimos
        INTEGER efectivo_esperado_centimos
        INTEGER efectivo_contado_centimos
        INTEGER diferencia_centimos
    }
```

## Notas

- El dinero se guarda en céntimos, como enteros.
- Las fechas son texto: `yyyy-MM-dd` para vencimientos y `yyyy-MM-ddTHH:mm:ss` para ventas, movimientos y cierres. Es la hora local.
- El stock solo cambia junto con un registro en `movimientos_stock`. La suma de los movimientos de un producto es igual a su stock.
- `detalle_venta` guarda el precio del momento de la venta.
- `cierre_id` se asigna solo a las ventas en efectivo.
- SQLite pide activar las claves foráneas en cada conexión; lo hace `ConnectionFactory`.

El detalle de las restricciones está en [schema.sql](../src/TiendaMascotas.Data/Sql/schema.sql).
