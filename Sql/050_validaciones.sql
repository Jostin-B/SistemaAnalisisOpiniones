USE [sistema_analisis_opiniones];
GO

SELECT tabla, cantidad
FROM dbo.v_conteos_carga
ORDER BY tabla;

SELECT 'producto_categoria' AS relacion, COUNT_BIG(*) AS huerfanos
FROM dbo.productos p
LEFT JOIN dbo.categoria c ON c.id_categoria = p.id_categoria
WHERE c.id_categoria IS NULL
UNION ALL
SELECT 'fuente_tipo', COUNT_BIG(*)
FROM dbo.fuente_datos f
LEFT JOIN dbo.tipo_fuente t ON t.id_tipo_fuente = f.id_tipo_fuente
WHERE t.id_tipo_fuente IS NULL
UNION ALL
SELECT 'opinion_cliente', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.cliente c ON c.id_cliente = o.id_cliente
WHERE o.id_cliente IS NOT NULL
    AND c.id_cliente IS NULL
UNION ALL
SELECT 'opinion_producto', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.productos p ON p.id_producto = o.id_producto
WHERE p.id_producto IS NULL
UNION ALL
SELECT 'opinion_fuente', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.fuente_datos f ON f.id_fuente = o.id_fuente
WHERE f.id_fuente IS NULL
UNION ALL
SELECT 'opinion_clasificacion', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.clasificacion c ON c.id_clasificacion = o.id_clasificacion
WHERE c.id_clasificacion IS NULL
UNION ALL
SELECT 'opinion_encuesta', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.encuestas e ON e.id_encuesta = o.id_encuesta
WHERE o.id_encuesta IS NOT NULL
    AND e.id_encuesta IS NULL
UNION ALL
SELECT 'opinion_review', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.resenas_web r ON r.id_review = o.id_review
WHERE o.id_review IS NOT NULL
    AND r.id_review IS NULL
UNION ALL
SELECT 'opinion_comment', COUNT_BIG(*)
FROM dbo.opiniones o
LEFT JOIN dbo.comentarios_sociales s ON s.id_comment = o.id_comment
WHERE o.id_comment IS NOT NULL
    AND s.id_comment IS NULL;

SELECT 'email' AS clave, CONVERT(varchar(150), email) AS valor, COUNT_BIG(*) AS cantidad
FROM dbo.cliente
WHERE email IS NOT NULL
GROUP BY email HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'categoria', nombre_categoria, COUNT_BIG(*)
FROM dbo.categoria
GROUP BY nombre_categoria HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'tipo_fuente', nombre_tipo_fuente, COUNT_BIG(*)
FROM dbo.tipo_fuente
GROUP BY nombre_tipo_fuente HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'clasificacion', nombre_clasificacion, COUNT_BIG(*)
FROM dbo.clasificacion
GROUP BY nombre_clasificacion HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'id_encuesta', CONVERT(varchar(150), id_encuesta), COUNT_BIG(*)
FROM dbo.opiniones
WHERE id_encuesta IS NOT NULL
GROUP BY id_encuesta HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'id_review', id_review, COUNT_BIG(*)
FROM dbo.opiniones
WHERE id_review IS NOT NULL
GROUP BY id_review HAVING COUNT_BIG(*)>1
UNION ALL
SELECT 'id_comment', id_comment, COUNT_BIG(*)
FROM dbo.opiniones
WHERE id_comment IS NOT NULL
GROUP BY id_comment HAVING COUNT_BIG(*)>1;

SELECT *
FROM dbo.v_productos_categorias
ORDER BY id_producto;

SELECT *
FROM dbo.v_fuentes_tipos
ORDER BY id_fuente;

SELECT *
FROM dbo.v_origenes_no_consolidados
ORDER BY origen, id_origen;

SELECT origen, diagnostico_fuente, COUNT_BIG(*) AS cantidad
FROM dbo.v_origenes_no_consolidados
GROUP BY origen, diagnostico_fuente;

SELECT COUNT_BIG(*) AS encuestas_con_referencias_ausentes
FROM dbo.encuestas e
LEFT JOIN dbo.cliente c ON c.id_cliente = TRY_CONVERT(int, e.id_cliente_origen)
LEFT JOIN dbo.productos p ON p.id_producto = TRY_CONVERT(int, e.id_producto_origen)
WHERE c.id_cliente IS NULL OR p.id_producto IS NULL;

SELECT id_opinion
FROM dbo.opiniones
WHERE (CASE WHEN id_encuesta IS NULL THEN 0 ELSE 1 END
    +CASE WHEN id_review IS NULL THEN 0 ELSE 1 END
    +CASE WHEN id_comment IS NULL THEN 0 ELSE 1 END) <> 1;

SELECT nombre_tipo_fuente, COUNT_BIG(*) AS candidatos
FROM dbo.v_fuentes_tipos
GROUP BY nombre_tipo_fuente;

SELECT name, 'FK' AS tipo
FROM sys.foreign_keys
WHERE is_disabled = 1 OR is_not_trusted = 1
UNION ALL
SELECT name, 'CHECK'
FROM sys.check_constraints
WHERE is_disabled = 1 OR is_not_trusted = 1;
GO
