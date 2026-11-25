USE [DW_Analisis_Opiniones];
GO
SET NOCOUNT ON;

DECLARE @ProductoId varchar(50),
        @ProductoNombre varchar(150),
        @ProductoCategoria varchar(100),
        @ProductoPrueba varchar(150),
        @ClienteId varchar(50),
        @ClienteNombre varchar(150),
        @ClienteEmail varchar(150),
        @ClientePrueba varchar(150);

SELECT TOP (1)
    @ProductoId = ID_Producto_origen,
    @ProductoNombre = Nombre_producto,
    @ProductoCategoria = Categoria
FROM dbo.DM_Producto
ORDER BY ID_Producto_dim;

SELECT TOP (1)
    @ClienteId = ID_Cliente_origen,
    @ClienteNombre = Nombre,
    @ClienteEmail = Email
FROM dbo.DM_Cliente
ORDER BY ID_Cliente_dim;

IF @ProductoId IS NULL OR @ClienteId IS NULL
    THROW 51200, 'La prueba Tipo 1 requiere Producto y Cliente cargados.', 1;

SET @ProductoPrueba = LEFT(@ProductoNombre, 149)
    + CASE WHEN RIGHT(@ProductoNombre, 1) = 'X' THEN 'Y' ELSE 'X' END;
SET @ClientePrueba = LEFT(@ClienteNombre, 149)
    + CASE WHEN RIGHT(@ClienteNombre, 1) = 'X' THEN 'Y' ELSE 'X' END;

DECLARE @ProductoResultado TABLE (Resultado varchar(20));
DECLARE @ClienteResultado TABLE (Resultado varchar(20));

BEGIN TRANSACTION;

INSERT INTO @ProductoResultado
EXEC dbo.SP_Cargar_DM_Producto @ProductoId, @ProductoPrueba, @ProductoCategoria;

INSERT INTO @ClienteResultado
EXEC dbo.SP_Cargar_DM_Cliente @ClienteId, @ClientePrueba, @ClienteEmail;

SELECT N'DM_Producto' AS Dimension, Resultado FROM @ProductoResultado
UNION ALL
SELECT N'DM_Cliente', Resultado FROM @ClienteResultado;

ROLLBACK TRANSACTION;

SELECT N'DM_Producto' AS Dimension,
    CASE WHEN Nombre_producto = @ProductoNombre THEN N'RESTAURADO' ELSE N'ALTERADO' END AS Estado
FROM dbo.DM_Producto
WHERE ID_Producto_origen = @ProductoId
UNION ALL
SELECT N'DM_Cliente',
    CASE WHEN Nombre = @ClienteNombre THEN N'RESTAURADO' ELSE N'ALTERADO' END
FROM dbo.DM_Cliente
WHERE ID_Cliente_origen = @ClienteId;
GO
