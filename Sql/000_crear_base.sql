USE [master];
GO

IF DB_ID(N'sistema_analisis_opiniones') IS NULL
EXEC(N'CREATE DATABASE [sistema_analisis_opiniones]');
GO
