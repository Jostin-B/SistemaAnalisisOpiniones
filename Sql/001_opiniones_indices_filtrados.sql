SET XACT_ABORT ON;

SET ANSI_NULLS ON;

SET QUOTED_IDENTIFIER ON;

SET ANSI_PADDING ON;

SET ANSI_WARNINGS ON;

SET CONCAT_NULL_YIELDS_NULL ON;

SET ARITHABORT ON;

SET NUMERIC_ROUNDABORT OFF;

BEGIN TRANSACTION;

IF EXISTS (SELECT 1
    FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_comment')
ALTER TABLE dbo.opiniones DROP CONSTRAINT uq_opinion_comment;

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_comment')
CREATE UNIQUE INDEX uq_opinion_comment ON dbo.opiniones(id_comment)
WHERE id_comment IS NOT NULL;

IF EXISTS (SELECT 1
    FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_review')
ALTER TABLE dbo.opiniones DROP CONSTRAINT uq_opinion_review;

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_review')
CREATE UNIQUE INDEX uq_opinion_review ON dbo.opiniones(id_review)
WHERE id_review IS NOT NULL;

IF EXISTS (SELECT 1
    FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_encuesta')
ALTER TABLE dbo.opiniones DROP CONSTRAINT uq_opinion_encuesta;

IF NOT EXISTS (SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.opiniones')
        AND name = 'uq_opinion_encuesta')
CREATE UNIQUE INDEX uq_opinion_encuesta ON dbo.opiniones(id_encuesta)
WHERE id_encuesta IS NOT NULL;

COMMIT;
