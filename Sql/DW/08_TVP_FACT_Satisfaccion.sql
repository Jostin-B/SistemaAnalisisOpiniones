USE [DW_Analisis_Opiniones];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.SP_Cargar_FACT_Satisfaccion', N'P') IS NOT NULL
    DROP PROCEDURE dbo.SP_Cargar_FACT_Satisfaccion;
GO

IF TYPE_ID(N'dbo.TYPE_FACT_Satisfaccion') IS NOT NULL
    DROP TYPE dbo.TYPE_FACT_Satisfaccion;
GO

CREATE TYPE dbo.TYPE_FACT_Satisfaccion AS TABLE
(
    ID_Producto_dim int NOT NULL,
    ID_Cliente_dim int NULL,
    ID_Fecha int NOT NULL,
    ID_Fuente_dim int NOT NULL,
    ID_Origen varchar(50) NOT NULL,
    Puntaje_Normalizado decimal(5,2) NOT NULL,
    Es_Satisfecho bit NOT NULL,
    Cantidad_Evaluacion int NOT NULL,
    PRIMARY KEY (ID_Fuente_dim, ID_Origen)
);
GO

CREATE PROCEDURE dbo.SP_Cargar_FACT_Satisfaccion
    @Satisfacciones dbo.TYPE_FACT_Satisfaccion READONLY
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
            SAVE TRANSACTION CargaFactSatisfaccion;

        MERGE dbo.FACT_Satisfaccion WITH (HOLDLOCK) AS destino
        USING @Satisfacciones AS origen
            ON destino.ID_Fuente_dim = origen.ID_Fuente_dim
           AND destino.ID_Origen = origen.ID_Origen
        WHEN MATCHED AND
        (
               destino.ID_Producto_dim <> origen.ID_Producto_dim
            OR ISNULL(destino.ID_Cliente_dim, -1) <> ISNULL(origen.ID_Cliente_dim, -1)
            OR destino.ID_Fecha <> origen.ID_Fecha
            OR destino.Puntaje_Normalizado <> origen.Puntaje_Normalizado
            OR destino.Es_Satisfecho <> origen.Es_Satisfecho
            OR destino.Cantidad_Evaluacion <> origen.Cantidad_Evaluacion
        ) THEN
            UPDATE SET
                ID_Producto_dim = origen.ID_Producto_dim,
                ID_Cliente_dim = origen.ID_Cliente_dim,
                ID_Fecha = origen.ID_Fecha,
                Puntaje_Normalizado = origen.Puntaje_Normalizado,
                Es_Satisfecho = origen.Es_Satisfecho,
                Cantidad_Evaluacion = origen.Cantidad_Evaluacion
        WHEN NOT MATCHED BY TARGET THEN
            INSERT
            (
                ID_Producto_dim,
                ID_Cliente_dim,
                ID_Fecha,
                ID_Fuente_dim,
                ID_Origen,
                Puntaje_Normalizado,
                Es_Satisfecho,
                Cantidad_Evaluacion
            )
            VALUES
            (
                origen.ID_Producto_dim,
                origen.ID_Cliente_dim,
                origen.ID_Fecha,
                origen.ID_Fuente_dim,
                origen.ID_Origen,
                origen.Puntaje_Normalizado,
                origen.Es_Satisfecho,
                origen.Cantidad_Evaluacion
            )
        OUTPUT $action INTO @Cambios (Accion);

        DECLARE @Insertados int =
            (SELECT COUNT(*) FROM @Cambios WHERE Accion = N'INSERT');
        DECLARE @Actualizados int =
            (SELECT COUNT(*) FROM @Cambios WHERE Accion = N'UPDATE');
        DECLARE @SinCambios int =
            (SELECT COUNT(*) FROM @Satisfacciones) - @Insertados - @Actualizados;

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT
            @Insertados AS Insertados,
            @Actualizados AS Actualizados,
            @SinCambios AS SinCambios,
            (SELECT COUNT_BIG(*) FROM dbo.FACT_Satisfaccion) AS TotalFinal;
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
            ROLLBACK TRANSACTION CargaFactSatisfaccion;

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
