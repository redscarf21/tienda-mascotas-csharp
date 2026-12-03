-- Datos ficticios. @hoy es la fecha en que se crea la base, para que las alertas
-- siempre tengan productos vencidos, por vencer y lejanos.
INSERT INTO categorias (id, nombre) VALUES
    (1, 'Alimento'),
    (2, 'Accesorios y juguetes'),
    (3, 'Higiene y cuidado');

INSERT INTO productos
    (codigo, nombre, presentacion, categoria_id, precio_centimos, stock, stock_minimo, fecha_vencimiento)
VALUES
    ('ALI-001', 'Croquetas Pelunzo para perro adulto', 'Bolsa de 1 kg',   1, 1850, 20, 5, date(@hoy, '+180 days')),
    ('ALI-002', 'Croquetas Pelunzo para cachorro',     'Bolsa de 1 kg',   1, 2100,  4, 5, date(@hoy, '+30 days')),
    ('ALI-003', 'Croquetas Miaurín para gato',         'Bolsa de 500 g',  1, 1250, 15, 4, date(@hoy, '+31 days')),
    ('ALI-004', 'Lata Miaurín sabor atún',             'Lata de 156 g',   1,  650, 30, 8, date(@hoy)),
    ('ALI-005', 'Lata Pelunzo sabor pollo',            'Lata de 330 g',   1,  890, 10, 3, date(@hoy, '-1 days')),
    ('ALI-006', 'Galletas Huesito',                    'Bolsa de 200 g',  1,  700,  6, 6, date(@hoy, '-40 days')),
    ('ALI-007', 'Semillas Trinofino para canario',     'Bolsa de 400 g',  1,  590, 12, 4, date(@hoy, '+15 days')),
    ('ACC-001', 'Correa Paseolín',                     '1.5 m',           2, 2500,  8, 2, NULL),
    ('ACC-002', 'Plato Comilón de acero',              'Mediano',         2, 1600,  3, 3, NULL),
    ('ACC-003', 'Pelota Rebotona',                     NULL,              2,  800, 25, 5, NULL),
    ('ACC-004', 'Ratón de tela Miaurín',               NULL,              2,  950,  0, 4, NULL),
    ('ACC-005', 'Cama Sueñopeludo',                    'Talla M',         2, 6900,  2, 1, NULL),
    ('HIG-001', 'Champú Patalimpia',                   'Frasco de 250 ml', 3, 1990,  9, 3, date(@hoy, '+400 days')),
    ('HIG-002', 'Arena Gatuna Brisa',                  'Bolsa de 4 kg',   3, 2200, 14, 5, NULL),
    ('HIG-003', 'Cepillo Pelosuave',                   NULL,              3, 1400,  7, 2, NULL);

-- El stock inicial también queda en el historial.
INSERT INTO movimientos_stock (producto_id, tipo, cantidad, fecha_hora, motivo)
SELECT id, 'ENTRADA', stock, @hoy || 'T00:00:00', 'Stock inicial'
FROM productos
WHERE stock > 0;
