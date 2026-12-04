USE [sistema_analisis_opiniones];
GO
SET NOCOUNT ON;

WITH OrigenFacts AS
(
    SELECT
        N'ENCUESTA' AS TipoOrigen,
        CONVERT(varchar(50), e.id_encuesta) AS ID_Origen,
        e.id_producto_origen AS ProductoOrigen,
        e.id_cliente_origen AS ClienteOrigen,
        e.fecha,
        e.fuente_origen AS Canal,
        CONVERT(varchar(100), NULL) AS Plataforma,
        e.clasificacion_origen AS Clasificacion,
        CONVERT(varchar(max), NULL) AS ComentarioSocial,
        e.puntaje_satisfaccion AS Puntaje
    FROM dbo.encuestas e

    UNION ALL

    SELECT
        N'RESENA',
        r.id_review,
        CONVERT(varchar(50), TRY_CONVERT(int, STUFF(r.id_producto_origen, 1, 1, ''))),
        CONVERT(varchar(50), TRY_CONVERT(int, STUFF(r.id_cliente_origen, 1, 1, ''))),
        r.fecha,
        N'SitioWeb',
        NULL,
        CASE
            WHEN r.rating >= 4 THEN N'Positiva'
            WHEN r.rating = 3 THEN N'Neutra'
            WHEN r.rating <= 2 THEN N'Negativa'
        END,
        NULL,
        r.rating
    FROM dbo.resenas_web r

    UNION ALL

    SELECT
        N'SOCIAL',
        s.id_comment,
        CONVERT(varchar(50), TRY_CONVERT(int, STUFF(s.id_producto_origen, 1, 1, ''))),
        CASE WHEN s.id_cliente_origen IS NULL THEN NULL
             ELSE CONVERT(varchar(50), TRY_CONVERT(int, STUFF(s.id_cliente_origen, 1, 1, '')))
        END,
        s.fecha,
        N'RedSocial',
        s.fuente_origen,
        NULL,
        s.comentario,
        NULL
    FROM dbo.comentarios_sociales s
)
SELECT
    o.TipoOrigen,
    o.ID_Origen,
    CONVERT(bit, CASE WHEN o.ClienteOrigen IS NULL THEN 0 ELSE 1 END) AS TieneClienteOrigen,
    p.ID_Producto_dim,
    c.ID_Cliente_dim,
    d.ID_Fecha,
    f.ID_Fuente_dim,
    k.ID_Clasificacion_dim,
    o.ComentarioSocial,
    o.Puntaje
FROM OrigenFacts o
LEFT JOIN DW_Analisis_Opiniones.dbo.DM_Producto p
    ON p.ID_Producto_origen = o.ProductoOrigen
LEFT JOIN DW_Analisis_Opiniones.dbo.DM_Cliente c
    ON c.ID_Cliente_origen = o.ClienteOrigen
LEFT JOIN DW_Analisis_Opiniones.dbo.DM_Fecha d
    ON d.Fecha = o.fecha
LEFT JOIN DW_Analisis_Opiniones.dbo.DM_Fuente f
    ON f.Canal = o.Canal
   AND ISNULL(f.Plataforma, '') = ISNULL(o.Plataforma, '')
LEFT JOIN DW_Analisis_Opiniones.dbo.DM_Clasificacion k
    ON k.Clasificacion = o.Clasificacion
ORDER BY o.TipoOrigen, o.ID_Origen;
GO
