USE [DW_Analisis_Opiniones];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DM_Fuente')
      AND name = N'UQ_DM_Fuente_Natural'
)
BEGIN
    IF EXISTS
    (
        SELECT Tipo_fuente, Canal, Plataforma
        FROM dbo.DM_Fuente
        GROUP BY Tipo_fuente, Canal, Plataforma
        HAVING COUNT_BIG(*) > 1
    )
        THROW 51010, 'DM_Fuente contiene claves de negocio duplicadas.', 1;

    CREATE UNIQUE INDEX UQ_DM_Fuente_Natural
        ON dbo.DM_Fuente (Tipo_fuente, Canal, Plataforma);
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Cargar_DM_Producto
    @ID_Producto_origen varchar(50),
    @Nombre_producto varchar(150),
    @Categoria varchar(100)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END,
            @Resultado varchar(20);

    BEGIN TRY
        IF @OwnTransaction = 1 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ETLCarga;

        IF EXISTS
        (
            SELECT 1 FROM dbo.DM_Producto WITH (UPDLOCK, HOLDLOCK)
            WHERE ID_Producto_origen = @ID_Producto_origen
        )
        BEGIN
            UPDATE dbo.DM_Producto
            SET Nombre_producto = @Nombre_producto, Categoria = @Categoria
            WHERE ID_Producto_origen = @ID_Producto_origen
              AND (Nombre_producto <> @Nombre_producto OR Categoria <> @Categoria);
            SET @Resultado = CASE WHEN @@ROWCOUNT > 0 THEN 'ACTUALIZADO' ELSE 'SIN_CAMBIOS' END;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.DM_Producto (ID_Producto_origen, Nombre_producto, Categoria)
            VALUES (@ID_Producto_origen, @Nombre_producto, @Categoria);
            SET @Resultado = 'INSERTADO';
        END;

        IF @OwnTransaction = 1 COMMIT TRANSACTION;
        SELECT @Resultado AS Resultado;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(), @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(), @LineaError int = ERROR_LINE();
        IF @OwnTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ETLCarga;
        EXEC dbo.SP_RegistrarErrorETL @Procedimiento, @MensajeError, @NumeroError,
            @Severidad, @Estado, @LineaError;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Cargar_DM_Cliente
    @ID_Cliente_origen varchar(50),
    @Nombre varchar(150),
    @Email varchar(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END,
            @Resultado varchar(20);

    BEGIN TRY
        IF @OwnTransaction = 1 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ETLCarga;

        IF EXISTS
        (
            SELECT 1 FROM dbo.DM_Cliente WITH (UPDLOCK, HOLDLOCK)
            WHERE ID_Cliente_origen = @ID_Cliente_origen
        )
        BEGIN
            UPDATE dbo.DM_Cliente
            SET Nombre = @Nombre, Email = @Email
            WHERE ID_Cliente_origen = @ID_Cliente_origen
              AND
              (
                  Nombre <> @Nombre OR Email <> @Email
                  OR (Email IS NULL AND @Email IS NOT NULL)
                  OR (Email IS NOT NULL AND @Email IS NULL)
              );
            SET @Resultado = CASE WHEN @@ROWCOUNT > 0 THEN 'ACTUALIZADO' ELSE 'SIN_CAMBIOS' END;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.DM_Cliente (ID_Cliente_origen, Nombre, Email)
            VALUES (@ID_Cliente_origen, @Nombre, @Email);
            SET @Resultado = 'INSERTADO';
        END;

        IF @OwnTransaction = 1 COMMIT TRANSACTION;
        SELECT @Resultado AS Resultado;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(), @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(), @LineaError int = ERROR_LINE();
        IF @OwnTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ETLCarga;
        EXEC dbo.SP_RegistrarErrorETL @Procedimiento, @MensajeError, @NumeroError,
            @Severidad, @Estado, @LineaError;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Cargar_DM_Fecha
    @Fecha date, @Dia int, @Mes int, @Nombre_mes varchar(20), @Trimestre int, @Anio int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END,
            @Resultado varchar(20);

    BEGIN TRY
        IF @OwnTransaction = 1 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ETLCarga;
        IF NOT EXISTS (SELECT 1 FROM dbo.DM_Fecha WITH (UPDLOCK, HOLDLOCK) WHERE Fecha = @Fecha)
        BEGIN
            INSERT INTO dbo.DM_Fecha (Fecha, Dia, Mes, Nombre_mes, Trimestre, Anio)
            VALUES (@Fecha, @Dia, @Mes, @Nombre_mes, @Trimestre, @Anio);
            SET @Resultado = 'INSERTADO';
        END
        ELSE SET @Resultado = 'SIN_CAMBIOS';
        IF @OwnTransaction = 1 COMMIT TRANSACTION;
        SELECT @Resultado AS Resultado;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(), @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(), @LineaError int = ERROR_LINE();
        IF @OwnTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ETLCarga;
        EXEC dbo.SP_RegistrarErrorETL @Procedimiento, @MensajeError, @NumeroError,
            @Severidad, @Estado, @LineaError;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Cargar_DM_Fuente
    @Tipo_fuente varchar(50), @Canal varchar(50), @Plataforma varchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END,
            @Resultado varchar(20);

    BEGIN TRY
        IF @OwnTransaction = 1 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ETLCarga;
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.DM_Fuente WITH (UPDLOCK, HOLDLOCK)
            WHERE Tipo_fuente = @Tipo_fuente AND Canal = @Canal
              AND (Plataforma = @Plataforma OR (Plataforma IS NULL AND @Plataforma IS NULL))
        )
        BEGIN
            INSERT INTO dbo.DM_Fuente (Tipo_fuente, Canal, Plataforma)
            VALUES (@Tipo_fuente, @Canal, @Plataforma);
            SET @Resultado = 'INSERTADO';
        END
        ELSE SET @Resultado = 'SIN_CAMBIOS';
        IF @OwnTransaction = 1 COMMIT TRANSACTION;
        SELECT @Resultado AS Resultado;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(), @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(), @LineaError int = ERROR_LINE();
        IF @OwnTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ETLCarga;
        EXEC dbo.SP_RegistrarErrorETL @Procedimiento, @MensajeError, @NumeroError,
            @Severidad, @Estado, @LineaError;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.SP_Cargar_DM_Clasificacion
    @Clasificacion varchar(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @OwnTransaction bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END,
            @Resultado varchar(20);

    BEGIN TRY
        IF @OwnTransaction = 1 BEGIN TRANSACTION;
        ELSE SAVE TRANSACTION ETLCarga;
        IF NOT EXISTS
        (
            SELECT 1 FROM dbo.DM_Clasificacion WITH (UPDLOCK, HOLDLOCK)
            WHERE Clasificacion = @Clasificacion
        )
        BEGIN
            INSERT INTO dbo.DM_Clasificacion (Clasificacion)
            VALUES (@Clasificacion);
            SET @Resultado = 'INSERTADO';
        END
        ELSE SET @Resultado = 'SIN_CAMBIOS';
        IF @OwnTransaction = 1 COMMIT TRANSACTION;
        SELECT @Resultado AS Resultado;
    END TRY
    BEGIN CATCH
        DECLARE @Procedimiento nvarchar(128) = ERROR_PROCEDURE(),
                @MensajeError nvarchar(4000) = ERROR_MESSAGE(),
                @NumeroError int = ERROR_NUMBER(), @Severidad int = ERROR_SEVERITY(),
                @Estado int = ERROR_STATE(), @LineaError int = ERROR_LINE();
        IF @OwnTransaction = 1 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @OwnTransaction = 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION ETLCarga;
        EXEC dbo.SP_RegistrarErrorETL @Procedimiento, @MensajeError, @NumeroError,
            @Severidad, @Estado, @LineaError;
        THROW;
    END CATCH;
END;
GO
