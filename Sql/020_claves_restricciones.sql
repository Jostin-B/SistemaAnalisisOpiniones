USE [sistema_analisis_opiniones];
GO

SET ANSI_NULLS ON;

SET QUOTED_IDENTIFIER ON;

SET ANSI_PADDING ON;

SET ANSI_WARNINGS ON;

SET CONCAT_NULL_YIELDS_NULL ON;

SET ARITHABORT ON;

SET NUMERIC_ROUNDABORT OFF;
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.categoria')
        AND name = N'pk_categoria')
ALTER TABLE [dbo].[categoria]
    ADD CONSTRAINT [pk_categoria] PRIMARY KEY CLUSTERED ([id_categoria] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.clasificacion')
        AND name = N'pk_clasificacion')
ALTER TABLE [dbo].[clasificacion]
    ADD CONSTRAINT [pk_clasificacion] PRIMARY KEY CLUSTERED ([id_clasificacion] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.cliente')
        AND name = N'pk_cliente')
ALTER TABLE [dbo].[cliente]
    ADD CONSTRAINT [pk_cliente] PRIMARY KEY CLUSTERED ([id_cliente] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.comentarios_sociales')
        AND name = N'pk_comentarios_sociales')
ALTER TABLE [dbo].[comentarios_sociales]
    ADD CONSTRAINT [pk_comentarios_sociales] PRIMARY KEY CLUSTERED ([id_comment] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.encuestas')
        AND name = N'pk_encuestas')
ALTER TABLE [dbo].[encuestas]
    ADD CONSTRAINT [pk_encuestas] PRIMARY KEY CLUSTERED ([id_encuesta] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.fuente_datos')
        AND name = N'pk_fuente_datos')
ALTER TABLE [dbo].[fuente_datos]
    ADD CONSTRAINT [pk_fuente_datos] PRIMARY KEY CLUSTERED ([id_fuente] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.opiniones')
        AND name = N'pk_opiniones')
ALTER TABLE [dbo].[opiniones]
    ADD CONSTRAINT [pk_opiniones] PRIMARY KEY CLUSTERED ([id_opinion] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.productos')
        AND name = N'pk_productos')
ALTER TABLE [dbo].[productos]
    ADD CONSTRAINT [pk_productos] PRIMARY KEY CLUSTERED ([id_producto] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.resenas_web')
        AND name = N'pk_resenas_web')
ALTER TABLE [dbo].[resenas_web]
    ADD CONSTRAINT [pk_resenas_web] PRIMARY KEY CLUSTERED ([id_review] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.tipo_fuente')
        AND name = N'pk_tipo_fuente')
ALTER TABLE [dbo].[tipo_fuente]
    ADD CONSTRAINT [pk_tipo_fuente] PRIMARY KEY CLUSTERED ([id_tipo_fuente] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.categoria')
        AND name = N'uq_categoria_nombre')
ALTER TABLE [dbo].[categoria]
    ADD CONSTRAINT [uq_categoria_nombre] UNIQUE NONCLUSTERED ([nombre_categoria] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.clasificacion')
        AND name = N'uq_clasificacion_nombre')
ALTER TABLE [dbo].[clasificacion]
    ADD CONSTRAINT [uq_clasificacion_nombre] UNIQUE NONCLUSTERED ([nombre_clasificacion] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.cliente')
        AND name = N'uq_cliente_email')
ALTER TABLE [dbo].[cliente]
    ADD CONSTRAINT [uq_cliente_email] UNIQUE NONCLUSTERED ([email] ASC);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.opiniones')
        AND name = N'uq_opinion_comment')
CREATE UNIQUE NONCLUSTERED INDEX [uq_opinion_comment] ON [dbo].[opiniones] ([id_comment] ASC)
WHERE ([id_comment] IS NOT NULL);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.opiniones')
        AND name = N'uq_opinion_encuesta')
CREATE UNIQUE NONCLUSTERED INDEX [uq_opinion_encuesta] ON [dbo].[opiniones] ([id_encuesta] ASC)
WHERE ([id_encuesta] IS NOT NULL);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.opiniones')
        AND name = N'uq_opinion_review')
CREATE UNIQUE NONCLUSTERED INDEX [uq_opinion_review] ON [dbo].[opiniones] ([id_review] ASC)
WHERE ([id_review] IS NOT NULL);
GO

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.tipo_fuente')
        AND name = N'uq_tipo_fuente_nombre')
ALTER TABLE [dbo].[tipo_fuente]
    ADD CONSTRAINT [uq_tipo_fuente_nombre] UNIQUE NONCLUSTERED ([nombre_tipo_fuente] ASC);
GO

IF OBJECT_ID(N'dbo.fk_opinion_cliente', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_cliente]
    FOREIGN KEY ([id_cliente])
    REFERENCES [dbo].[cliente] ([id_cliente]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_clasificacion', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_clasificacion]
    FOREIGN KEY ([id_clasificacion])
    REFERENCES [dbo].[clasificacion] ([id_clasificacion]);
GO

IF OBJECT_ID(N'dbo.fk_fuente_tipo', N'F') IS NULL
ALTER TABLE [dbo].[fuente_datos] WITH CHECK
    ADD CONSTRAINT [fk_fuente_tipo]
    FOREIGN KEY ([id_tipo_fuente])
    REFERENCES [dbo].[tipo_fuente] ([id_tipo_fuente]);
GO

IF OBJECT_ID(N'dbo.fk_producto_categoria', N'F') IS NULL
ALTER TABLE [dbo].[productos] WITH CHECK
    ADD CONSTRAINT [fk_producto_categoria]
    FOREIGN KEY ([id_categoria])
    REFERENCES [dbo].[categoria] ([id_categoria]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_fuente', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_fuente]
    FOREIGN KEY ([id_fuente])
    REFERENCES [dbo].[fuente_datos] ([id_fuente]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_producto', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_producto]
    FOREIGN KEY ([id_producto])
    REFERENCES [dbo].[productos] ([id_producto]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_encuesta', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_encuesta]
    FOREIGN KEY ([id_encuesta])
    REFERENCES [dbo].[encuestas] ([id_encuesta]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_review', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_review]
    FOREIGN KEY ([id_review])
    REFERENCES [dbo].[resenas_web] ([id_review]);
GO

IF OBJECT_ID(N'dbo.fk_opinion_comment', N'F') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [fk_opinion_comment]
    FOREIGN KEY ([id_comment])
    REFERENCES [dbo].[comentarios_sociales] ([id_comment]);
GO

IF OBJECT_ID(N'dbo.ck_encuesta_puntaje', N'C') IS NULL
ALTER TABLE [dbo].[encuestas] WITH CHECK
    ADD CONSTRAINT [ck_encuesta_puntaje] CHECK ([puntaje_satisfaccion] IS NULL OR [puntaje_satisfaccion] >= (1)
        AND [puntaje_satisfaccion] <= (5));
GO

IF OBJECT_ID(N'dbo.ck_review_rating', N'C') IS NULL
ALTER TABLE [dbo].[resenas_web] WITH CHECK
    ADD CONSTRAINT [ck_review_rating] CHECK ([rating] IS NULL OR [rating] >= (1)
        AND [rating] <= (5));
GO

IF OBJECT_ID(N'dbo.ck_opinion_puntaje', N'C') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [ck_opinion_puntaje] CHECK ([puntaje_satisfaccion] IS NULL OR [puntaje_satisfaccion] >= (1)
        AND [puntaje_satisfaccion] <= (5));
GO

IF OBJECT_ID(N'dbo.ck_opinion_un_origen', N'C') IS NULL
ALTER TABLE [dbo].[opiniones] WITH CHECK
    ADD CONSTRAINT [ck_opinion_un_origen] CHECK (((case when [id_encuesta] IS NOT NULL then (1) else (0) end+case when [id_review] IS NOT NULL then (1) else (0) end)+case when [id_comment] IS NOT NULL then (1) else (0) end) = (1));
GO
