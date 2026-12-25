/* Nabz v3.3.0 — run once on an existing v3.2 database. Back up first. */
IF COL_LENGTH('Stories','AuthorUserId') IS NULL ALTER TABLE Stories ADD AuthorUserId nvarchar(450) NULL;
IF COL_LENGTH('Stories','ReviewedByUserId') IS NULL ALTER TABLE Stories ADD ReviewedByUserId nvarchar(450) NULL;
IF COL_LENGTH('Stories','WorkflowStatus') IS NULL ALTER TABLE Stories ADD WorkflowStatus nvarchar(24) NOT NULL CONSTRAINT DF_Stories_WorkflowStatus DEFAULT 'Draft';
IF COL_LENGTH('Stories','ReviewNote') IS NULL ALTER TABLE Stories ADD ReviewNote nvarchar(2000) NOT NULL CONSTRAINT DF_Stories_ReviewNote DEFAULT '';
IF COL_LENGTH('Stories','SubmittedAtUtc') IS NULL ALTER TABLE Stories ADD SubmittedAtUtc datetime2 NULL;
IF COL_LENGTH('Stories','ReviewedAtUtc') IS NULL ALTER TABLE Stories ADD ReviewedAtUtc datetime2 NULL;
UPDATE Stories SET WorkflowStatus = CASE WHEN IsPublished = 1 THEN 'Published' ELSE 'Draft' END WHERE WorkflowStatus = 'Draft' AND IsPublished = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Stories_AuthorUserId_WorkflowStatus' AND object_id=OBJECT_ID('Stories')) CREATE INDEX IX_Stories_AuthorUserId_WorkflowStatus ON Stories(AuthorUserId,WorkflowStatus);
IF OBJECT_ID('EditorialNotifications','U') IS NULL
BEGIN
 CREATE TABLE EditorialNotifications(Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,UserId nvarchar(450) NOT NULL,Title nvarchar(160) NOT NULL,Message nvarchar(1000) NOT NULL,Link nvarchar(300) NOT NULL,IsRead bit NOT NULL,CreatedAtUtc datetime2 NOT NULL);
 CREATE INDEX IX_EditorialNotifications_UserId_IsRead_CreatedAtUtc ON EditorialNotifications(UserId,IsRead,CreatedAtUtc DESC);
END;
IF OBJECT_ID('EditorialAuditLogs','U') IS NULL
BEGIN
 CREATE TABLE EditorialAuditLogs(Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,StoryId int NOT NULL,ActorUserId nvarchar(450) NOT NULL,ActorName nvarchar(120) NOT NULL,Action nvarchar(40) NOT NULL,Details nvarchar(2000) NOT NULL,CreatedAtUtc datetime2 NOT NULL,
 CONSTRAINT FK_EditorialAuditLogs_Stories_StoryId FOREIGN KEY(StoryId) REFERENCES Stories(Id) ON DELETE CASCADE);
 CREATE INDEX IX_EditorialAuditLogs_StoryId_CreatedAtUtc ON EditorialAuditLogs(StoryId,CreatedAtUtc DESC);
END;
