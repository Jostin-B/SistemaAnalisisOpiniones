USE [DW_Analisis_Opiniones];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.ETL_ErrorLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ETL_ErrorLog
    (
        ID_Error bigint IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_ETL_ErrorLog PRIMARY KEY,
        FechaHora datetime2(3) NOT NULL
            CONSTRAINT DF_ETL_ErrorLog_FechaHora DEFAULT SYSUTCDATETIME(),
        Procedimiento nvarchar(128) NULL,
        MensajeError nvarchar(4000) NOT NULL,
        NumeroError int NOT NULL,
        Severidad int NOT NULL,
        Estado int NOT NULL,
        LineaError int NOT NULL
    );
END;
GO

-- El log participa en la transacción del llamador: un ROLLBACK externo también
-- revierte el log. En una transacción no confirmable no es posible escribirlo.
-- El fallo del log se informa sin reemplazar la excepción original de carga.
CREATE OR ALTER PROCEDURE dbo.SP_RegistrarErrorETL
    @Procedimiento nvarchar(128),
    @MensajeError nvarchar(4000),
    @NumeroError int,
    @Severidad int,
    @Estado int,
    @LineaError int
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        INSERT INTO dbo.ETL_ErrorLog
            (Procedimiento, MensajeError, NumeroError, Severidad, Estado, LineaError)
        VALUES
            (@Procedimiento, @MensajeError, @NumeroError, @Severidad, @Estado, @LineaError);
    END TRY
    BEGIN CATCH
        PRINT CONCAT(N'No se pudo registrar el error ETL: ', ERROR_MESSAGE());
    END CATCH;
END;
GO
