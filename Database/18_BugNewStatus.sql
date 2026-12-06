USE ScrumbanDB;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Bug_Status')
    ALTER TABLE dbo.Bug DROP CONSTRAINT CK_Bug_Status;

UPDATE dbo.Bug
SET Status = 'NEW'
WHERE Status IN ('OPEN', 'REOPENED');

DECLARE @defaultName SYSNAME;
SELECT @defaultName = dc.name
FROM sys.default_constraints dc
JOIN sys.columns c ON c.default_object_id = dc.object_id
WHERE dc.parent_object_id = OBJECT_ID('dbo.Bug') AND c.name = 'Status';
IF @defaultName IS NOT NULL
BEGIN
    DECLARE @dropDefaultSql NVARCHAR(300) = N'ALTER TABLE dbo.Bug DROP CONSTRAINT ' + QUOTENAME(@defaultName);
    EXEC sys.sp_executesql @dropDefaultSql;
END;

ALTER TABLE dbo.Bug ADD CONSTRAINT DF_Bug_Status DEFAULT 'NEW' FOR Status;
ALTER TABLE dbo.Bug WITH CHECK ADD CONSTRAINT CK_Bug_Status
    CHECK (Status IN ('NEW','IN_PROGRESS','RESOLVED','CLOSED'));

COMMIT TRANSACTION;
GO
