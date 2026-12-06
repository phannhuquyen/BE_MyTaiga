USE ScrumbanDB;
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Bug', 'DueDate') IS NULL
    ALTER TABLE dbo.Bug ADD DueDate DATE NULL;

IF OBJECT_ID('dbo.BugAttachment', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BugAttachment (
        BugAttachmentId BIGINT IDENTITY(1,1) NOT NULL,
        BugId BIGINT NOT NULL,
        FileName NVARCHAR(255) NOT NULL,
        FilePath VARCHAR(500) NOT NULL,
        FileSize BIGINT NOT NULL,
        UploadedBy BIGINT NOT NULL,
        UploadedAt DATETIME2(0) NOT NULL CONSTRAINT DF_BugAttachment_UploadedAt DEFAULT GETDATE(),
        CONSTRAINT PK_BugAttachment PRIMARY KEY (BugAttachmentId),
        CONSTRAINT FK_BugAttachment_Bug FOREIGN KEY (BugId) REFERENCES dbo.Bug(BugId) ON DELETE CASCADE,
        CONSTRAINT FK_BugAttachment_User FOREIGN KEY (UploadedBy) REFERENCES dbo.[User](UserId)
    );
    CREATE INDEX IX_BugAttachment_Bug ON dbo.BugAttachment(BugId, UploadedAt DESC);
END;

COMMIT TRANSACTION;
GO
