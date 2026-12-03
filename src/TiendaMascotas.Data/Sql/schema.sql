CREATE TABLE categorias (
    id     INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre TEXT NOT NULL UNIQUE
);

CREATE TABLE productos (
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    codigo            TEXT NOT NULL UNIQUE,
    nombre            TEXT NOT NULL,
    presentacion      TEXT CHECK (length(presentacion) <= 60),
    categoria_id      INTEGER NOT NULL REFERENCES categorias (id),
    precio_centimos   INTEGER NOT NULL CHECK (precio_centimos > 0),
    stock             INTEGER NOT NULL CHECK (stock >= 0),
    stock_minimo      INTEGER NOT NULL DEFAULT 0 CHECK (stock_minimo >= 0),
    fecha_vencimiento TEXT, -- yyyy-MM-dd; NULL si el producto no vence
    activo            INTEGER NOT NULL DEFAULT 1 CHECK (activo IN (0, 1))
);

CREATE TABLE cierres_caja (
    id                         INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha_hora                 TEXT NOT NULL,
    efectivo_inicial_centimos  INTEGER NOT NULL CHECK (efectivo_inicial_centimos >= 0),
    efectivo_esperado_centimos INTEGER NOT NULL,
    efectivo_contado_centimos  INTEGER NOT NULL CHECK (efectivo_contado_centimos >= 0),
    diferencia_centimos        INTEGER NOT NULL
);

CREATE TABLE ventas (
    id                      INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha_hora              TEXT NOT NULL,
    metodo_pago             TEXT NOT NULL CHECK (metodo_pago IN ('EFECTIVO', 'TARJETA', 'BILLETERA')),
    total_centimos          INTEGER NOT NULL CHECK (total_centimos > 0),
    monto_recibido_centimos INTEGER, -- solo efectivo
    cierre_id               INTEGER REFERENCES cierres_caja (id)
);

CREATE TABLE detalle_venta (
    id                       INTEGER PRIMARY KEY AUTOINCREMENT,
    venta_id                 INTEGER NOT NULL REFERENCES ventas (id),
    producto_id              INTEGER NOT NULL REFERENCES productos (id),
    cantidad                 INTEGER NOT NULL CHECK (cantidad > 0),
    precio_unitario_centimos INTEGER NOT NULL
);

CREATE TABLE movimientos_stock (
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    producto_id INTEGER NOT NULL REFERENCES productos (id),
    tipo        TEXT NOT NULL CHECK (tipo IN ('ENTRADA', 'VENTA', 'AJUSTE')),
    cantidad    INTEGER NOT NULL, -- con signo: positiva suma, negativa resta
    fecha_hora  TEXT NOT NULL,
    motivo      TEXT,
    venta_id    INTEGER REFERENCES ventas (id)
);

-- productos(codigo) ya tiene un índice único por la restricción UNIQUE.
CREATE INDEX idx_ventas_fecha_hora ON ventas (fecha_hora);
CREATE INDEX idx_detalle_venta_venta_id ON detalle_venta (venta_id);
