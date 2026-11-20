USE [sistema_analisis_opiniones];
GO

IF OBJECT_ID(N'dbo.categoria', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[categoria] (
        [id_categoria] int IDENTITY(1, 1) NOT NULL,
        [nombre_categoria] varchar(100) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.clasificacion', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[clasificacion] (
        [id_clasificacion] int IDENTITY(1, 1) NOT NULL,
        [nombre_clasificacion] varchar(50) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.cliente', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[cliente] (
        [id_cliente] int IDENTITY(1, 1) NOT NULL,
        [nombre] varchar(150) NOT NULL,
        [email] varchar(150) NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.comentarios_sociales', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[comentarios_sociales] (
        [id_comment] varchar(20) NOT NULL,
        [id_cliente_origen] varchar(30) NULL,
        [id_producto_origen] varchar(30) NOT NULL,
        [fuente_origen] varchar(50) NULL,
        [fecha] date NOT NULL,
        [comentario] varchar(max) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.encuestas', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[encuestas] (
        [id_encuesta] bigint NOT NULL,
        [id_cliente_origen] varchar(30) NULL,
        [id_producto_origen] varchar(30) NULL,
        [fecha] date NOT NULL,
        [comentario] varchar(max) NOT NULL,
        [clasificacion_origen] varchar(50) NULL,
        [puntaje_satisfaccion] smallint NULL,
        [fuente_origen] varchar(100) NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.fuente_datos', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[fuente_datos] (
        [id_fuente] varchar(20) NOT NULL,
        [id_tipo_fuente] int NOT NULL,
        [fecha_carga] date NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.opiniones', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[opiniones] (
        [id_opinion] bigint IDENTITY(1, 1) NOT NULL,
        [id_cliente] int NULL,
        [id_producto] int NOT NULL,
        [id_fuente] varchar(20) NOT NULL,
        [id_clasificacion] int NOT NULL,
        [id_encuesta] bigint NULL,
        [id_review] varchar(20) NULL,
        [id_comment] varchar(20) NULL,
        [fecha] date NOT NULL,
        [comentario] varchar(max) NOT NULL,
        [puntaje_satisfaccion] smallint NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.productos', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[productos] (
        [id_producto] int IDENTITY(1, 1) NOT NULL,
        [id_categoria] int NOT NULL,
        [nombre] varchar(150) NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.resenas_web', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[resenas_web] (
        [id_review] varchar(20) NOT NULL,
        [id_cliente_origen] varchar(30) NULL,
        [id_producto_origen] varchar(30) NULL,
        [fecha] date NOT NULL,
        [comentario] varchar(max) NOT NULL,
        [rating] smallint NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.tipo_fuente', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[tipo_fuente] (
        [id_tipo_fuente] int IDENTITY(1, 1) NOT NULL,
        [nombre_tipo_fuente] varchar(100) NOT NULL
    );
END;
GO
