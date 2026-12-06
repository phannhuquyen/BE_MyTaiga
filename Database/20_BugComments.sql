USE ScrumbanDB;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

IF OBJECT_ID('dbo.BugComment', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BugComment (
        BugCommentId BIGINT IDENTITY(1,1) NOT NULL,
        BugId BIGINT NOT NULL,
        UserId BIGINT NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_BugComment_CreatedAt DEFAULT GETDATE(),
        UpdatedAt DATETIME2(0) NULL,
        CONSTRAINT PK_BugComment PRIMARY KEY (BugCommentId),
        CONSTRAINT FK_BugComment_Bug FOREIGN KEY (BugId) REFERENCES dbo.Bug(BugId) ON DELETE CASCADE,
        CONSTRAINT FK_BugComment_User FOREIGN KEY (UserId) REFERENCES dbo.[User](UserId),
        CONSTRAINT CK_BugComment_Content CHECK (LEN(LTRIM(RTRIM(Content))) BETWEEN 1 AND 5000)
    );
    CREATE INDEX IX_BugComment_Bug_Created ON dbo.BugComment(BugId, CreatedAt DESC, BugCommentId DESC);
    CREATE INDEX IX_BugComment_User ON dbo.BugComment(UserId);
END;

COMMIT TRANSACTION;
GO
