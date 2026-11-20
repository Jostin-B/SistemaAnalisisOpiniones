USE [sistema_analisis_opiniones];
GO

CREATE OR ALTER PROCEDURE dbo.usp_resumen_carga
AS
BEGIN
    SET NOCOUNT ON;
    SELECT tabla, cantidad
    FROM dbo.v_conteos_carga
    ORDER BY tabla;
    SELECT origen, diagnostico_fuente, COUNT_BIG(*) AS no_consolidados
    FROM dbo.v_origenes_no_consolidados
    GROUP BY origen, diagnostico_fuente;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_origenes_no_consolidados
@Origen varchar(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Origen IS NOT NULL
        AND @Origen NOT IN ('Encuesta', 'ResenaWeb', 'ComentarioSocial')
    THROW 51001, 'Origen no reconocido.', 1;
    SELECT origen,
        id_origen,
        id_cliente_origen,
        id_producto_origen,
        plataforma,
        tipo_demostrado,
        candidatos_fuente,
        diagnostico_fuente
    FROM dbo.v_origenes_no_consolidados
    WHERE @Origen IS NULL OR origen = @Origen
    ORDER BY origen, id_origen;
END;
GO
