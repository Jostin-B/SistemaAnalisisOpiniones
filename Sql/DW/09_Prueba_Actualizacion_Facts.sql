USE [DW_Analisis_Opiniones];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;
BEGIN TRY
    DECLARE @Opinion dbo.TYPE_FACT_Opiniones;
    DECLARE @OpinionFuente int;
    DECLARE @OpinionOrigen varchar(50);
    DECLARE @ClasificacionOriginal int;

    SELECT TOP (1)
        @OpinionFuente = f.ID_Fuente_dim,
        @OpinionOrigen = f.ID_Origen,
        @ClasificacionOriginal = f.ID_Clasificacion_dim
    FROM dbo.FACT_Opiniones f
    ORDER BY f.ID_Fact_Opinion;

    IF @OpinionOrigen IS NULL
        THROW 51020, 'FACT_Opiniones no contiene datos para la prueba.', 1;

    INSERT INTO @Opinion
    (
        ID_Producto_dim, ID_Cliente_dim, ID_Fecha, ID_Fuente_dim,
        ID_Clasificacion_dim, ID_Origen, Cantidad_Opinion
    )
    SELECT
        f.ID_Producto_dim,
        f.ID_Cliente_dim,
        f.ID_Fecha,
        f.ID_Fuente_dim,
        (SELECT TOP (1) c.ID_Clasificacion_dim
         FROM dbo.DM_Clasificacion c
         WHERE c.ID_Clasificacion_dim <> f.ID_Clasificacion_dim
         ORDER BY c.ID_Clasificacion_dim),
        f.ID_Origen,
        f.Cantidad_Opinion
    FROM dbo.FACT_Opiniones f
    WHERE f.ID_Fuente_dim = @OpinionFuente
      AND f.ID_Origen = @OpinionOrigen;

    EXEC dbo.SP_Cargar_FACT_Opiniones @Opiniones = @Opinion;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.FACT_Opiniones
        WHERE ID_Fuente_dim = @OpinionFuente
          AND ID_Origen = @OpinionOrigen
          AND ID_Clasificacion_dim <> @ClasificacionOriginal
    )
        THROW 51021, 'La actualización controlada de FACT_Opiniones no se aplicó.', 1;

    DECLARE @Satisfaccion dbo.TYPE_FACT_Satisfaccion;
    DECLARE @SatisfaccionFuente int;
    DECLARE @SatisfaccionOrigen varchar(50);
    DECLARE @PuntajeOriginal decimal(5,2);

    SELECT TOP (1)
        @SatisfaccionFuente = f.ID_Fuente_dim,
        @SatisfaccionOrigen = f.ID_Origen,
        @PuntajeOriginal = f.Puntaje_Normalizado
    FROM dbo.FACT_Satisfaccion f
    ORDER BY f.ID_Fact_Satisfaccion;

    IF @SatisfaccionOrigen IS NULL
        THROW 51022, 'FACT_Satisfaccion no contiene datos para la prueba.', 1;

    INSERT INTO @Satisfaccion
    (
        ID_Producto_dim, ID_Cliente_dim, ID_Fecha, ID_Fuente_dim,
        ID_Origen, Puntaje_Normalizado, Es_Satisfecho, Cantidad_Evaluacion
    )
    SELECT
        f.ID_Producto_dim,
        f.ID_Cliente_dim,
        f.ID_Fecha,
        f.ID_Fuente_dim,
        f.ID_Origen,
        CASE WHEN f.Puntaje_Normalizado = 5 THEN 4 ELSE 5 END,
        CONVERT(bit, 1),
        f.Cantidad_Evaluacion
    FROM dbo.FACT_Satisfaccion f
    WHERE f.ID_Fuente_dim = @SatisfaccionFuente
      AND f.ID_Origen = @SatisfaccionOrigen;

    EXEC dbo.SP_Cargar_FACT_Satisfaccion @Satisfacciones = @Satisfaccion;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.FACT_Satisfaccion
        WHERE ID_Fuente_dim = @SatisfaccionFuente
          AND ID_Origen = @SatisfaccionOrigen
          AND Puntaje_Normalizado <> @PuntajeOriginal
    )
        THROW 51023, 'La actualización controlada de FACT_Satisfaccion no se aplicó.', 1;

    SELECT N'ACTUALIZACION_COMPROBADA; ROLLBACK_PENDIENTE' AS Resultado;
    ROLLBACK TRANSACTION;
    SELECT N'ROLLBACK_OK' AS Resultado;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
