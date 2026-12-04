USE [DW_Analisis_Opiniones];
GO
SET NOCOUNT ON;

DECLARE @DuplicadosOpiniones bigint =
(
    SELECT COUNT_BIG(*)
    FROM
    (
        SELECT ID_Fuente_dim, ID_Origen
        FROM dbo.FACT_Opiniones
        GROUP BY ID_Fuente_dim, ID_Origen
        HAVING COUNT(*) > 1
    ) d
);
DECLARE @DuplicadosSatisfaccion bigint =
(
    SELECT COUNT_BIG(*)
    FROM
    (
        SELECT ID_Fuente_dim, ID_Origen
        FROM dbo.FACT_Satisfaccion
        GROUP BY ID_Fuente_dim, ID_Origen
        HAVING COUNT(*) > 1
    ) d
);
DECLARE @FkInvalidasOpiniones bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Opiniones f
    LEFT JOIN dbo.DM_Producto p ON p.ID_Producto_dim = f.ID_Producto_dim
    LEFT JOIN dbo.DM_Cliente c ON c.ID_Cliente_dim = f.ID_Cliente_dim
    LEFT JOIN dbo.DM_Fecha d ON d.ID_Fecha = f.ID_Fecha
    LEFT JOIN dbo.DM_Fuente s ON s.ID_Fuente_dim = f.ID_Fuente_dim
    LEFT JOIN dbo.DM_Clasificacion k ON k.ID_Clasificacion_dim = f.ID_Clasificacion_dim
    WHERE p.ID_Producto_dim IS NULL
       OR (f.ID_Cliente_dim IS NOT NULL AND c.ID_Cliente_dim IS NULL)
       OR d.ID_Fecha IS NULL
       OR s.ID_Fuente_dim IS NULL
       OR k.ID_Clasificacion_dim IS NULL
);
DECLARE @FkInvalidasSatisfaccion bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Satisfaccion f
    LEFT JOIN dbo.DM_Producto p ON p.ID_Producto_dim = f.ID_Producto_dim
    LEFT JOIN dbo.DM_Cliente c ON c.ID_Cliente_dim = f.ID_Cliente_dim
    LEFT JOIN dbo.DM_Fecha d ON d.ID_Fecha = f.ID_Fecha
    LEFT JOIN dbo.DM_Fuente s ON s.ID_Fuente_dim = f.ID_Fuente_dim
    WHERE p.ID_Producto_dim IS NULL
       OR (f.ID_Cliente_dim IS NOT NULL AND c.ID_Cliente_dim IS NULL)
       OR d.ID_Fecha IS NULL
       OR s.ID_Fuente_dim IS NULL
);
DECLARE @MedidasInvalidasOpiniones bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Opiniones
    WHERE Cantidad_Opinion <> 1
);
DECLARE @MedidasInvalidasSatisfaccion bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Satisfaccion
    WHERE Puntaje_Normalizado < 1
       OR Puntaje_Normalizado > 5
       OR Es_Satisfecho <> CONVERT(bit, CASE WHEN Puntaje_Normalizado >= 4 THEN 1 ELSE 0 END)
       OR Cantidad_Evaluacion <> 1
);
DECLARE @NulosInvalidosOpiniones bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Opiniones
    WHERE ID_Producto_dim IS NULL
       OR ID_Fecha IS NULL
       OR ID_Fuente_dim IS NULL
       OR ID_Clasificacion_dim IS NULL
       OR ID_Origen IS NULL
       OR Cantidad_Opinion IS NULL
);
DECLARE @NulosInvalidosSatisfaccion bigint =
(
    SELECT COUNT_BIG(*)
    FROM dbo.FACT_Satisfaccion
    WHERE ID_Producto_dim IS NULL
       OR ID_Fecha IS NULL
       OR ID_Fuente_dim IS NULL
       OR ID_Origen IS NULL
       OR Puntaje_Normalizado IS NULL
       OR Es_Satisfecho IS NULL
       OR Cantidad_Evaluacion IS NULL
);
DECLARE @Errores bigint = (SELECT COUNT_BIG(*) FROM dbo.ETL_ErrorLog);

IF OBJECT_ID(N'dbo.SP_Cargar_FACT_Opiniones', N'P') IS NULL
    THROW 51030, 'Falta SP_Cargar_FACT_Opiniones.', 1;
IF OBJECT_ID(N'dbo.SP_Cargar_FACT_Satisfaccion', N'P') IS NULL
    THROW 51031, 'Falta SP_Cargar_FACT_Satisfaccion.', 1;
IF TYPE_ID(N'dbo.TYPE_FACT_Opiniones') IS NULL
    THROW 51032, 'Falta TYPE_FACT_Opiniones.', 1;
IF TYPE_ID(N'dbo.TYPE_FACT_Satisfaccion') IS NULL
    THROW 51033, 'Falta TYPE_FACT_Satisfaccion.', 1;
IF NOT EXISTS
(
    SELECT 1 FROM sys.table_types tt
    JOIN sys.indexes i ON i.object_id = tt.type_table_object_id
    WHERE tt.user_type_id = TYPE_ID(N'dbo.TYPE_FACT_Opiniones')
      AND i.is_primary_key = 1
)
    THROW 51034, 'TYPE_FACT_Opiniones no tiene PRIMARY KEY.', 1;
IF NOT EXISTS
(
    SELECT 1 FROM sys.table_types tt
    JOIN sys.indexes i ON i.object_id = tt.type_table_object_id
    WHERE tt.user_type_id = TYPE_ID(N'dbo.TYPE_FACT_Satisfaccion')
      AND i.is_primary_key = 1
)
    THROW 51035, 'TYPE_FACT_Satisfaccion no tiene PRIMARY KEY.', 1;
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.FACT_Opiniones')
      AND name = N'UX_FACT_Opiniones_Fuente_Origen'
      AND is_unique = 1
)
    THROW 51036, 'Falta el índice UNIQUE de FACT_Opiniones.', 1;
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.FACT_Satisfaccion')
      AND name = N'UX_FACT_Satisfaccion_Fuente_Origen'
      AND is_unique = 1
)
    THROW 51037, 'Falta el índice UNIQUE de FACT_Satisfaccion.', 1;

SELECT N'FACT_Opiniones' AS Fact, COUNT_BIG(*) AS Registros FROM dbo.FACT_Opiniones
UNION ALL
SELECT N'FACT_Satisfaccion', COUNT_BIG(*) FROM dbo.FACT_Satisfaccion;

SELECT N'Duplicados FACT_Opiniones' AS Validacion, @DuplicadosOpiniones AS Incidencias
UNION ALL SELECT N'Duplicados FACT_Satisfaccion', @DuplicadosSatisfaccion
UNION ALL SELECT N'FK inválidas FACT_Opiniones', @FkInvalidasOpiniones
UNION ALL SELECT N'FK inválidas FACT_Satisfaccion', @FkInvalidasSatisfaccion
UNION ALL SELECT N'Medidas inválidas FACT_Opiniones', @MedidasInvalidasOpiniones
UNION ALL SELECT N'Medidas inválidas FACT_Satisfaccion', @MedidasInvalidasSatisfaccion
UNION ALL SELECT N'NULL inválidos FACT_Opiniones', @NulosInvalidosOpiniones
UNION ALL SELECT N'NULL inválidos FACT_Satisfaccion', @NulosInvalidosSatisfaccion
UNION ALL SELECT N'Errores ETL registrados', @Errores;

IF @DuplicadosOpiniones <> 0 OR @DuplicadosSatisfaccion <> 0
   OR @FkInvalidasOpiniones <> 0 OR @FkInvalidasSatisfaccion <> 0
   OR @MedidasInvalidasOpiniones <> 0 OR @MedidasInvalidasSatisfaccion <> 0
   OR @NulosInvalidosOpiniones <> 0 OR @NulosInvalidosSatisfaccion <> 0
   OR @Errores <> 0
    THROW 51038, 'La validación de Facts detectó incidencias.', 1;

SELECT N'VALIDACION_OK' AS Resultado;
GO
