/* Run once against an existing NabzDb created by v3.1.0. Back up the database first. */
IF COL_LENGTH('Stories','ScheduledAtUtc') IS NULL ALTER TABLE Stories ADD ScheduledAtUtc datetime2 NULL;
IF COL_LENGTH('Stories','MetaTitle') IS NULL ALTER TABLE Stories ADD MetaTitle nvarchar(70) NOT NULL CONSTRAINT DF_Stories_MetaTitle DEFAULT '';
IF COL_LENGTH('Stories','MetaDescription') IS NULL ALTER TABLE Stories ADD MetaDescription nvarchar(320) NOT NULL CONSTRAINT DF_Stories_MetaDescription DEFAULT '';
IF COL_LENGTH('Stories','CanonicalUrl') IS NULL ALTER TABLE Stories ADD CanonicalUrl nvarchar(500) NOT NULL CONSTRAINT DF_Stories_CanonicalUrl DEFAULT '';
IF COL_LENGTH('Stories','SocialImageUrl') IS NULL ALTER TABLE Stories ADD SocialImageUrl nvarchar(500) NOT NULL CONSTRAINT DF_Stories_SocialImageUrl DEFAULT '';
IF COL_LENGTH('Stories','RobotsNoIndex') IS NULL ALTER TABLE Stories ADD RobotsNoIndex bit NOT NULL CONSTRAINT DF_Stories_RobotsNoIndex DEFAULT 0;
IF COL_LENGTH('Stories','ViewCount') IS NULL ALTER TABLE Stories ADD ViewCount bigint NOT NULL CONSTRAINT DF_Stories_ViewCount DEFAULT 0;
IF OBJECT_ID('StoryRevisions','U') IS NULL
BEGIN
 CREATE TABLE StoryRevisions(Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,StoryId int NOT NULL,Title nvarchar(240) NOT NULL,Excerpt nvarchar(500) NOT NULL,Content nvarchar(max) NOT NULL,AuthorName nvarchar(120) NOT NULL,ChangedBy nvarchar(256) NOT NULL,CreatedAtUtc datetime2 NOT NULL,
 CONSTRAINT FK_StoryRevisions_Stories_StoryId FOREIGN KEY(StoryId) REFERENCES Stories(Id) ON DELETE CASCADE);
 CREATE INDEX IX_StoryRevisions_StoryId_CreatedAtUtc ON StoryRevisions(StoryId,CreatedAtUtc DESC);
END;
IF OBJECT_ID('StoryViews','U') IS NULL
BEGIN
 CREATE TABLE StoryViews(Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,StoryId int NOT NULL,VisitorKey nvarchar(64) NOT NULL,ViewedAtUtc datetime2 NOT NULL,
 CONSTRAINT FK_StoryViews_Stories_StoryId FOREIGN KEY(StoryId) REFERENCES Stories(Id) ON DELETE CASCADE);
 CREATE INDEX IX_StoryViews_StoryId_VisitorKey_ViewedAtUtc ON StoryViews(StoryId,VisitorKey,ViewedAtUtc);
END;
