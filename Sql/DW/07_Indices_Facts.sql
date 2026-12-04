USE [sistema_analisis_opiniones];
GO
SET NOCOUNT ON;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.encuestas')
      AND i.type = 2
      AND 3 = (SELECT COUNT(*) FROM sys.index_columns ic
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                 AND ic.key_ordinal > 0)
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'fecha', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_producto_origen', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 3 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_cliente_origen', 'ColumnId'))
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_encuestas_FACT
        ON dbo.encuestas (fecha, id_producto_origen, id_cliente_origen)
        INCLUDE (id_encuesta, clasificacion_origen, puntaje_satisfaccion, fuente_origen);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.resenas_web')
      AND i.type = 2
      AND 3 = (SELECT COUNT(*) FROM sys.index_columns ic
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                 AND ic.key_ordinal > 0)
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'fecha', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_producto_origen', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 3 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_cliente_origen', 'ColumnId'))
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_resenas_web_FACT
        ON dbo.resenas_web (fecha, id_producto_origen, id_cliente_origen)
        INCLUDE (id_review, rating);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.comentarios_sociales')
      AND i.type = 2
      AND 4 = (SELECT COUNT(*) FROM sys.index_columns ic
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                 AND ic.key_ordinal > 0)
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'fecha', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_producto_origen', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 3 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'id_cliente_origen', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 4 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'fuente_origen', 'ColumnId'))
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_comentarios_sociales_FACT
        ON dbo.comentarios_sociales
            (fecha, id_producto_origen, id_cliente_origen, fuente_origen)
        INCLUDE (id_comment);
END;
GO

USE [DW_Analisis_Opiniones];
GO

IF EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.FACT_Opiniones')
      AND name = N'UX_FACT_Opiniones_Fuente_Origen'
      AND is_unique = 0
)
    THROW 51010, 'UX_FACT_Opiniones_Fuente_Origen existe pero no es UNIQUE.', 1;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.FACT_Opiniones')
      AND i.is_unique = 1
      AND 2 = (SELECT COUNT(*) FROM sys.index_columns ic
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                 AND ic.key_ordinal > 0)
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'ID_Fuente_dim', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'ID_Origen', 'ColumnId'))
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_FACT_Opiniones_Fuente_Origen
        ON dbo.FACT_Opiniones (ID_Fuente_dim, ID_Origen);
END;
GO

IF EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.FACT_Satisfaccion')
      AND name = N'UX_FACT_Satisfaccion_Fuente_Origen'
      AND is_unique = 0
)
    THROW 51011, 'UX_FACT_Satisfaccion_Fuente_Origen existe pero no es UNIQUE.', 1;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.FACT_Satisfaccion')
      AND i.is_unique = 1
      AND 2 = (SELECT COUNT(*) FROM sys.index_columns ic
               WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                 AND ic.key_ordinal > 0)
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 1 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'ID_Fuente_dim', 'ColumnId'))
      AND EXISTS (SELECT 1 FROM sys.index_columns ic
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND ic.key_ordinal = 2 AND ic.column_id = COLUMNPROPERTY(i.object_id, N'ID_Origen', 'ColumnId'))
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_FACT_Satisfaccion_Fuente_Origen
        ON dbo.FACT_Satisfaccion (ID_Fuente_dim, ID_Origen);
END;
GO
