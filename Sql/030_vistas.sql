USE [sistema_analisis_opiniones];
GO

CREATE OR ALTER VIEW dbo.v_productos_categorias AS
SELECT p.id_producto, p.nombre AS producto, c.id_categoria, c.nombre_categoria
FROM dbo.productos p JOIN dbo.categoria c ON c.id_categoria = p.id_categoria;
GO

CREATE OR ALTER VIEW dbo.v_fuentes_tipos AS
SELECT f.id_fuente, f.fecha_carga, t.id_tipo_fuente, t.nombre_tipo_fuente
FROM dbo.fuente_datos f JOIN dbo.tipo_fuente t ON t.id_tipo_fuente = f.id_tipo_fuente;
GO

CREATE OR ALTER VIEW dbo.v_conteos_carga AS
SELECT 'cliente' AS tabla, COUNT_BIG(*) AS cantidad
FROM dbo.cliente
UNION ALL
SELECT 'productos', COUNT_BIG(*)
FROM dbo.productos
UNION ALL
SELECT 'categoria', COUNT_BIG(*)
FROM dbo.categoria
UNION ALL
SELECT 'tipo_fuente', COUNT_BIG(*)
FROM dbo.tipo_fuente
UNION ALL
SELECT 'fuente_datos', COUNT_BIG(*)
FROM dbo.fuente_datos
UNION ALL
SELECT 'clasificacion', COUNT_BIG(*)
FROM dbo.clasificacion
UNION ALL
SELECT 'encuestas', COUNT_BIG(*)
FROM dbo.encuestas
UNION ALL
SELECT 'resenas_web', COUNT_BIG(*)
FROM dbo.resenas_web
UNION ALL
SELECT 'comentarios_sociales', COUNT_BIG(*)
FROM dbo.comentarios_sociales
UNION ALL
SELECT 'opiniones', COUNT_BIG(*)
FROM dbo.opiniones;
GO

CREATE OR ALTER VIEW dbo.v_origenes_no_consolidados AS
WITH origenes AS (
    SELECT 'Encuesta' AS origen,
        CONVERT(varchar(30), e.id_encuesta) AS id_origen,
        e.id_cliente_origen,
        e.id_producto_origen,
        e.fuente_origen AS plataforma,
        CONVERT(varchar(100), 'CSV') AS tipo_demostrado
    FROM dbo.encuestas e
    WHERE NOT EXISTS (SELECT 1
        FROM dbo.opiniones o
        WHERE o.id_encuesta = e.id_encuesta)
    UNION ALL
    SELECT 'ResenaWeb', r.id_review, r.id_cliente_origen, r.id_producto_origen, 'Web', 'Web'
    FROM dbo.resenas_web r
    WHERE NOT EXISTS (SELECT 1
        FROM dbo.opiniones o
        WHERE o.id_review = r.id_review)
    UNION ALL
    SELECT 'ComentarioSocial',
        s.id_comment,
        s.id_cliente_origen,
        s.id_producto_origen,
        s.fuente_origen,
        'Red Social'
    FROM dbo.comentarios_sociales s
    WHERE NOT EXISTS (SELECT 1
        FROM dbo.opiniones o
        WHERE o.id_comment = s.id_comment)
)
SELECT r.*, f.candidatos_fuente, CASE WHEN f.candidatos_fuente>1 THEN 'IdFuente ambiguo'
WHEN f.candidatos_fuente = 0 THEN 'No existe IdFuente del tipo demostrado'
ELSE 'Pendiente: revisar informe ETL y demas FK' END AS diagnostico_fuente
FROM origenes r
CROSS APPLY (SELECT COUNT_BIG(*) AS candidatos_fuente
    FROM dbo.v_fuentes_tipos f
    WHERE f.nombre_tipo_fuente = r.tipo_demostrado) f;
GO
