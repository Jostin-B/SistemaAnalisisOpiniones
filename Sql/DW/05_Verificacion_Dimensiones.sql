USE [DW_Analisis_Opiniones];
GO
SET NOCOUNT ON;

DECLARE @Objetos TABLE (Nombre sysname, Tipo char(2));
INSERT INTO @Objetos (Nombre, Tipo)
VALUES
    (N'ETL_ErrorLog', 'U'), (N'SP_RegistrarErrorETL', 'P'),
    (N'SP_Cargar_DM_Producto', 'P'), (N'SP_Cargar_DM_Cliente', 'P'),
    (N'SP_Cargar_DM_Fecha', 'P'), (N'SP_Cargar_DM_Fuente', 'P'),
    (N'SP_Cargar_DM_Clasificacion', 'P');

IF EXISTS (SELECT 1 FROM @Objetos WHERE OBJECT_ID(N'dbo.' + Nombre, Tipo) IS NULL)
    THROW 51100, 'Faltan objetos requeridos para la carga dimensional.', 1;

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DM_Fuente')
      AND name = N'UQ_DM_Fuente_Natural' AND is_unique = 1
)
    THROW 51101, 'Falta el índice único de la clave natural de DM_Fuente.', 1;

IF EXISTS (SELECT ID_Producto_origen FROM dbo.DM_Producto GROUP BY ID_Producto_origen HAVING COUNT_BIG(*) > 1)
    THROW 51102, 'DM_Producto contiene claves de negocio duplicadas.', 1;
IF EXISTS (SELECT ID_Cliente_origen FROM dbo.DM_Cliente GROUP BY ID_Cliente_origen HAVING COUNT_BIG(*) > 1)
    THROW 51103, 'DM_Cliente contiene claves de negocio duplicadas.', 1;
IF EXISTS (SELECT Fecha FROM dbo.DM_Fecha GROUP BY Fecha HAVING COUNT_BIG(*) > 1)
    THROW 51104, 'DM_Fecha contiene fechas duplicadas.', 1;
IF EXISTS
(
    SELECT Tipo_fuente, Canal, Plataforma FROM dbo.DM_Fuente
    GROUP BY Tipo_fuente, Canal, Plataforma HAVING COUNT_BIG(*) > 1
)
    THROW 51105, 'DM_Fuente contiene claves naturales duplicadas.', 1;
IF EXISTS (SELECT Clasificacion FROM dbo.DM_Clasificacion GROUP BY Clasificacion HAVING COUNT_BIG(*) > 1)
    THROW 51106, 'DM_Clasificacion contiene valores duplicados.', 1;

IF EXISTS
(
    SELECT 1 FROM dbo.DM_Fecha
    WHERE Dia <> DAY(Fecha) OR Mes <> MONTH(Fecha)
       OR Trimestre <> DATEPART(QUARTER, Fecha) OR Anio <> YEAR(Fecha)
       OR Nombre_mes <> CASE MONTH(Fecha)
            WHEN 1 THEN 'enero' WHEN 2 THEN 'febrero' WHEN 3 THEN 'marzo'
            WHEN 4 THEN 'abril' WHEN 5 THEN 'mayo' WHEN 6 THEN 'junio'
            WHEN 7 THEN 'julio' WHEN 8 THEN 'agosto' WHEN 9 THEN 'septiembre'
            WHEN 10 THEN 'octubre' WHEN 11 THEN 'noviembre' WHEN 12 THEN 'diciembre' END
)
    THROW 51107, 'DM_Fecha contiene atributos calendario inconsistentes.', 1;

IF EXISTS
(
    SELECT 1 FROM dbo.DM_Clasificacion
    WHERE Clasificacion NOT IN ('Positiva', 'Negativa', 'Neutra')
)
    THROW 51108, 'DM_Clasificacion contiene valores no aprobados.', 1;

DECLARE @FuentesEsperadas TABLE
(
    Tipo_fuente varchar(50) NOT NULL,
    Canal varchar(50) NOT NULL,
    Plataforma varchar(100) NULL
);
INSERT INTO @FuentesEsperadas (Tipo_fuente, Canal, Plataforma)
VALUES
    ('CSV', 'EncuestaInterna', NULL), ('Web', 'SitioWeb', NULL),
    ('Red Social', 'RedSocial', 'Facebook'),
    ('Red Social', 'RedSocial', 'Instagram'),
    ('Red Social', 'RedSocial', 'Twitter');

IF EXISTS
(
    SELECT Tipo_fuente, Canal, Plataforma FROM dbo.DM_Fuente
    EXCEPT SELECT Tipo_fuente, Canal, Plataforma FROM @FuentesEsperadas
)
OR EXISTS
(
    SELECT Tipo_fuente, Canal, Plataforma FROM @FuentesEsperadas
    EXCEPT SELECT Tipo_fuente, Canal, Plataforma FROM dbo.DM_Fuente
)
    THROW 51109, 'DM_Fuente no coincide con el mapeo aprobado.', 1;

SELECT N'DM_Producto' AS Dimension, COUNT_BIG(*) AS Registros FROM dbo.DM_Producto
UNION ALL SELECT N'DM_Cliente', COUNT_BIG(*) FROM dbo.DM_Cliente
UNION ALL SELECT N'DM_Fecha', COUNT_BIG(*) FROM dbo.DM_Fecha
UNION ALL SELECT N'DM_Fuente', COUNT_BIG(*) FROM dbo.DM_Fuente
UNION ALL SELECT N'DM_Clasificacion', COUNT_BIG(*) FROM dbo.DM_Clasificacion;

SELECT N'Duplicados' AS Validacion, 0 AS Incidencias
UNION ALL SELECT N'Fechas inconsistentes', 0
UNION ALL SELECT N'Clasificaciones invalidas', 0
UNION ALL SELECT N'Fuentes invalidas', 0;

SELECT COUNT_BIG(*) AS ErroresRegistrados FROM dbo.ETL_ErrorLog;
SELECT N'VALIDACION_OK' AS Resultado;
GO
