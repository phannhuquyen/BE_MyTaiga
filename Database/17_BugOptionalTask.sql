USE ScrumbanDB;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Bug', 'ProjectId') IS NULL
    ALTER TABLE dbo.Bug ADD ProjectId BIGINT NULL;

UPDATE b
SET ProjectId = t.ProjectId
FROM dbo.Bug b
JOIN dbo.Task t ON t.TaskId = b.TaskId
WHERE b.ProjectId IS NULL;

IF EXISTS (SELECT 1 FROM dbo.Bug WHERE ProjectId IS NULL)
    THROW 51017, 'Could not resolve ProjectId for every existing Bug.', 1;

ALTER TABLE dbo.Bug ALTER COLUMN ProjectId BIGINT NOT NULL;

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Bug_Task')
    ALTER TABLE dbo.Bug DROP CONSTRAINT FK_Bug_Task;
ALTER TABLE dbo.Bug ALTER COLUMN TaskId BIGINT NULL;
ALTER TABLE dbo.Bug ADD CONSTRAINT FK_Bug_Task
    FOREIGN KEY (TaskId) REFERENCES dbo.Task(TaskId) ON DELETE SET NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Bug_Project')
    ALTER TABLE dbo.Bug ADD CONSTRAINT FK_Bug_Project
        FOREIGN KEY (ProjectId) REFERENCES dbo.Project(ProjectId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Bug') AND name = 'IX_Bug_Project')
    CREATE INDEX IX_Bug_Project ON dbo.Bug(ProjectId);

COMMIT TRANSACTION;
GO
