USE [DW_Analisis_Opiniones];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.SP_Cargar_FACT_Opiniones', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_Cargar_FACT_Opiniones;
GO

IF TYPE_ID(N'dbo.TYPE_FACT_Opiniones') IS NOT NULL
    DROP TYPE dbo.TYPE_FACT_Opiniones;
GO

CREATE TYPE dbo.TYPE_FACT_Opiniones AS TABLE
(
    ID_Producto_dim int NOT NULL,
    ID_Cliente_dim int NULL,
    ID_Fecha int NOT NULL,
    ID_Fuente_dim int NOT NULL,
    ID_Clasificacion_dim int NOT NULL,
    ID_Origen varchar(50) NOT NULL,
    Cantidad_Opinion int NOT NULL,
    PRIMARY KEY (ID_Fuente_dim, ID_Origen)
);
GO

CREATE PROCEDURE dbo.SP_Cargar_FACT_Opiniones
    @Opiniones dbo.TYPE_FACT_Opiniones READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
    DECLARE @Cambios TABLE (Accion nvarchar(10) NOT NULL);

    BEGIN TRY
        IF @OwnTransaction = 1
            BEGIN TRANSACTION;
        ELSE
            SAVE TRANSACTION CargaFactOpiniones;

        MERGE dbo.FACT_Opiniones WITH (HOLDLOCK) AS destino
        USING @Opiniones AS origen
            ON destino.ID_Fuente_dim = origen.ID_Fuente_dim
           AND destino.ID_Origen = origen.ID_Origen
        WHEN MATCHED AND
        (
               destino.ID_Producto_dim <> origen.ID_Producto_dim
            OR ISNULL(destino.ID_Cliente_dim, -1) <> ISNULL(origen.ID_Cliente_dim, -1)
            OR destino.ID_Fecha <> origen.ID_Fecha
            OR destino.ID_Clasificacion_dim <> origen.ID_Clasificacion_dim
            OR destino.Cantidad_Opinion <> origen.Cantidad_Opinion
        ) THEN
            UPDATE SET
                ID_Producto_dim = origen.ID_Producto_dim,
                ID_Cliente_dim = origen.ID_Cliente_dim,
                ID_Fecha = origen.ID_Fecha,
                ID_Clasificacion_dim = origen.ID_Clasificacion_dim,
                Cantidad_Opinion = origen.Cantidad_Opinion
        WHEN NOT MATCHED BY TARGET THEN
            INSERT
            (
                ID_Producto_dim,
                ID_Cliente_dim,
                ID_Fecha,
                ID_Fuente_dim,
                ID_Clasificacion_dim,
                ID_Origen,
                Cantidad_Opinion
            )
            VALUES
            (
                origen.ID_Producto_dim,
                origen.ID_Cliente_dim,
                origen.ID_Fecha,
                origen.ID_Fuente_dim,
                origen.ID_Clasificacion_dim,
                origen.ID_Origen,
                origen.Cantidad_Opinion
            )
        OUTPUT $action INTO @Cambios (Accion);

        DECLARE @Insertados int =
            (SELECT COUNT(*) FROM @Cambios WHERE Accion = N'INSERT');
        DECLARE @Actualizados int =
            (SELECT COUNT(*) FROM @Cambios WHERE Accion = N'UPDATE');
        DECLARE @SinCambios int =
            (SELECT COUNT(*) FROM @Opiniones) - @Insertados - @Actualizados;

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT
            @Insertados AS Insertados,
            @Actualizados AS Actualizados,
            @SinCambios AS SinCambios,
            (SELECT COUNT_BIG(*) FROM dbo.FACT_Opiniones) AS TotalFinal;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(),
                @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(),
                @LineaError int = ERROR_LINE();

        IF @OwnTransaction = 1 AND XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1
            ROLLBACK TRANSACTION CargaFactOpiniones;

        EXEC dbo.SP_RegistrarErrorETL
            @Procedimiento = @Procedimiento,
            @MensajeError = @MensajeError,
            @NumeroError = @NumeroError,
            @Severidad = @Severidad,
            @Estado = @Estado,
            @LineaError = @LineaError;
        THROW;
    END CATCH;
END;
GO
