/* Nabz v3.7.0 — audience membership schema. Run once against NabzDb after backup. */
IF COL_LENGTH(N'dbo.Stories', N'IsPremiumOnly') IS NULL
 ALTER TABLE dbo.Stories ADD IsPremiumOnly bit NOT NULL CONSTRAINT DF_Stories_IsPremiumOnly DEFAULT(0);
IF OBJECT_ID(N'dbo.MemberAuthorFollows', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MemberAuthorFollows (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberAuthorFollows PRIMARY KEY,
  UserId nvarchar(450) NOT NULL, AuthorUserId nvarchar(450) NOT NULL, CreatedAtUtc datetime2 NOT NULL
 );
 CREATE UNIQUE INDEX IX_MemberAuthorFollows_UserId_AuthorUserId ON dbo.MemberAuthorFollows(UserId, AuthorUserId);
END;
IF OBJECT_ID(N'dbo.MemberCategoryFollows', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MemberCategoryFollows (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberCategoryFollows PRIMARY KEY,
  UserId nvarchar(450) NOT NULL, CategoryId int NOT NULL, CreatedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_MemberCategoryFollows_Categories_CategoryId FOREIGN KEY(CategoryId) REFERENCES dbo.Categories(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX IX_MemberCategoryFollows_UserId_CategoryId ON dbo.MemberCategoryFollows(UserId, CategoryId);
END;
IF OBJECT_ID(N'dbo.MemberNotifications', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MemberNotifications (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberNotifications PRIMARY KEY,
  UserId nvarchar(450) NOT NULL, Title nvarchar(160) NOT NULL, Message nvarchar(1000) NOT NULL,
  Link nvarchar(300) NOT NULL, IsRead bit NOT NULL, CreatedAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_MemberNotifications_UserId_IsRead_CreatedAtUtc ON dbo.MemberNotifications(UserId, IsRead, CreatedAtUtc);
END;
IF OBJECT_ID(N'dbo.MemberSubscriptionOrders', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MemberSubscriptionOrders (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MemberSubscriptionOrders PRIMARY KEY,
  UserId nvarchar(450) NOT NULL, PlanCode nvarchar(40) NOT NULL, PlanTitle nvarchar(120) NOT NULL,
  Amount decimal(18,2) NOT NULL, Currency nvarchar(8) NOT NULL, Status nvarchar(24) NOT NULL,
  Provider nvarchar(100) NOT NULL, ProviderReference nvarchar(160) NULL, CreatedAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_MemberSubscriptionOrders_UserId_CreatedAtUtc ON dbo.MemberSubscriptionOrders(UserId, CreatedAtUtc);
END;
GO
