/* Nabz v3.5.0 — run once after backup. */
IF COL_LENGTH('dbo.AspNetUsers','Bio') IS NULL ALTER TABLE dbo.AspNetUsers ADD Bio nvarchar(1000) NOT NULL CONSTRAINT DF_AspNetUsers_Bio DEFAULT('');
IF COL_LENGTH('dbo.AspNetUsers','AvatarUrl') IS NULL ALTER TABLE dbo.AspNetUsers ADD AvatarUrl nvarchar(500) NOT NULL CONSTRAINT DF_AspNetUsers_AvatarUrl DEFAULT('');
IF COL_LENGTH('dbo.AspNetUsers','WebsiteUrl') IS NULL ALTER TABLE dbo.AspNetUsers ADD WebsiteUrl nvarchar(500) NOT NULL CONSTRAINT DF_AspNetUsers_WebsiteUrl DEFAULT('');
IF OBJECT_ID('dbo.StoryReactions','U') IS NULL
BEGIN
 CREATE TABLE dbo.StoryReactions(Id bigint IDENTITY(1,1) PRIMARY KEY,StoryId int NOT NULL,VisitorKeyHash nvarchar(64) NOT NULL,CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_StoryReactions_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),CONSTRAINT FK_StoryReactions_Stories_StoryId FOREIGN KEY(StoryId) REFERENCES dbo.Stories(Id) ON DELETE CASCADE);
 CREATE UNIQUE INDEX IX_StoryReactions_StoryId_VisitorKeyHash ON dbo.StoryReactions(StoryId,VisitorKeyHash);
END;

IF OBJECT_ID('dbo.StoryRatings','U') IS NULL
BEGIN
 CREATE TABLE dbo.StoryRatings(Id bigint IDENTITY(1,1) PRIMARY KEY,StoryId int NOT NULL,VisitorKeyHash nvarchar(64) NOT NULL,Score tinyint NOT NULL,UpdatedAtUtc datetime2 NOT NULL CONSTRAINT DF_StoryRatings_UpdatedAtUtc DEFAULT(SYSUTCDATETIME()),CONSTRAINT FK_StoryRatings_Stories_StoryId FOREIGN KEY(StoryId) REFERENCES dbo.Stories(Id) ON DELETE CASCADE,CONSTRAINT CK_StoryRatings_Score CHECK(Score BETWEEN 1 AND 5));
 CREATE UNIQUE INDEX IX_StoryRatings_StoryId_VisitorKeyHash ON dbo.StoryRatings(StoryId,VisitorKeyHash);
END;
