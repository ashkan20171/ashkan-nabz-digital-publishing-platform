/* Ashkan Nabz v4.2.0 upgrade. Take a full backup before running. */
IF OBJECT_ID(N'dbo.BackgroundJobs', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.BackgroundJobs (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_BackgroundJobs PRIMARY KEY,
  JobType nvarchar(80) NOT NULL, PayloadJson nvarchar(4000) NOT NULL,
  Status nvarchar(24) NOT NULL CONSTRAINT DF_BackgroundJobs_Status DEFAULT N'Queued',
  Attempts int NOT NULL CONSTRAINT DF_BackgroundJobs_Attempts DEFAULT 0,
  MaxAttempts int NOT NULL CONSTRAINT DF_BackgroundJobs_MaxAttempts DEFAULT 1,
  AvailableAtUtc datetime2 NOT NULL, LockedAtUtc datetime2 NULL, CompletedAtUtc datetime2 NULL,
  LastError nvarchar(2000) NOT NULL CONSTRAINT DF_BackgroundJobs_LastError DEFAULT N'',
  CreatedAtUtc datetime2 NOT NULL
 );
 CREATE INDEX IX_BackgroundJobs_Status_AvailableAtUtc_CreatedAtUtc ON dbo.BackgroundJobs(Status, AvailableAtUtc, CreatedAtUtc);
END;
IF OBJECT_ID(N'dbo.EmailCampaignDeliveries', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.EmailCampaignDeliveries (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmailCampaignDeliveries PRIMARY KEY,
  CampaignId bigint NOT NULL, SubscriberId int NOT NULL, Email nvarchar(254) NOT NULL,
  Status nvarchar(24) NOT NULL CONSTRAINT DF_EmailCampaignDeliveries_Status DEFAULT N'Pending',
  Attempts int NOT NULL CONSTRAINT DF_EmailCampaignDeliveries_Attempts DEFAULT 0,
  LastError nvarchar(500) NOT NULL CONSTRAINT DF_EmailCampaignDeliveries_LastError DEFAULT N'', SentAtUtc datetime2 NULL,
  CONSTRAINT FK_EmailCampaignDeliveries_EmailCampaigns_CampaignId FOREIGN KEY(CampaignId) REFERENCES dbo.EmailCampaigns(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX IX_EmailCampaignDeliveries_CampaignId_SubscriberId ON dbo.EmailCampaignDeliveries(CampaignId, SubscriberId);
END;
IF OBJECT_ID(N'dbo.SubscriptionReminderLogs', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.SubscriptionReminderLogs (
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionReminderLogs PRIMARY KEY,
  UserId nvarchar(450) NOT NULL, SubscriptionExpiresAtUtc datetime2 NOT NULL,
  ReminderType nvarchar(16) NOT NULL, CreatedAtUtc datetime2 NOT NULL
 );
 CREATE UNIQUE INDEX IX_SubscriptionReminderLogs_UserId_SubscriptionExpiresAtUtc_ReminderType ON dbo.SubscriptionReminderLogs(UserId, SubscriptionExpiresAtUtc, ReminderType);
END;
