/* Ashkan Nabz v4.1.0 — Wallet, referrals, group plans and email campaigns.
   Back up NabzDb. Execute once on the existing SQL Server database. */
IF COL_LENGTH('dbo.AspNetUsers','ReferralCode') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD ReferralCode NVARCHAR(24) NOT NULL CONSTRAINT DF_AspNetUsers_ReferralCode DEFAULT N'';
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_AspNetUsers_ReferralCode' AND object_id=OBJECT_ID('dbo.AspNetUsers'))
    CREATE UNIQUE INDEX IX_AspNetUsers_ReferralCode ON dbo.AspNetUsers(ReferralCode) WHERE ReferralCode <> N'';
GO
IF COL_LENGTH('dbo.NewsletterSubscribers','UnsubscribeToken') IS NULL
    ALTER TABLE dbo.NewsletterSubscribers ADD UnsubscribeToken NVARCHAR(64) NOT NULL CONSTRAINT DF_NewsletterSubscribers_UnsubscribeToken DEFAULT N'';
IF COL_LENGTH('dbo.NewsletterSubscribers','UnsubscribedAtUtc') IS NULL
    ALTER TABLE dbo.NewsletterSubscribers ADD UnsubscribedAtUtc DATETIME2 NULL;
UPDATE dbo.NewsletterSubscribers SET UnsubscribeToken = UPPER(CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), NEWID())), 2)) WHERE UnsubscribeToken = N'';
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_NewsletterSubscribers_UnsubscribeToken' AND object_id=OBJECT_ID('dbo.NewsletterSubscribers'))
    CREATE UNIQUE INDEX IX_NewsletterSubscribers_UnsubscribeToken ON dbo.NewsletterSubscribers(UnsubscribeToken) WHERE UnsubscribeToken <> N'';
UPDATE dbo.NewsletterSubscribers SET IsConfirmed = 1 WHERE IsConfirmed = 0 AND UnsubscribedAtUtc IS NULL;
GO
IF OBJECT_ID(N'dbo.WalletTransactions', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.WalletTransactions (
  Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WalletTransactions PRIMARY KEY,
  UserId NVARCHAR(450) NOT NULL, ActorUserId NVARCHAR(450) NOT NULL CONSTRAINT DF_WalletTransactions_ActorUserId DEFAULT N'', Amount DECIMAL(18,2) NOT NULL,
  Kind NVARCHAR(16) NOT NULL, Reference NVARCHAR(80) NOT NULL,
  Description NVARCHAR(240) NOT NULL, RelatedOrderId BIGINT NULL,
  CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_WalletTransactions_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  CONSTRAINT CK_WalletTransactions_Amount CHECK (Amount <> 0)
 );
 CREATE UNIQUE INDEX IX_WalletTransactions_Reference ON dbo.WalletTransactions(Reference);
 CREATE INDEX IX_WalletTransactions_UserId_CreatedAtUtc ON dbo.WalletTransactions(UserId, CreatedAtUtc);
END;
IF COL_LENGTH('dbo.WalletTransactions','ActorUserId') IS NULL
    ALTER TABLE dbo.WalletTransactions ADD ActorUserId NVARCHAR(450) NOT NULL CONSTRAINT DF_WalletTransactions_ActorUserId DEFAULT N'';
GO
CREATE OR ALTER TRIGGER dbo.TR_WalletTransactions_AppendOnly
ON dbo.WalletTransactions
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51001, 'Wallet ledger is append-only. Add a compensating transaction instead.', 1;
END;
GO
IF OBJECT_ID(N'dbo.WalletTopUpOrders', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.WalletTopUpOrders (
  Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WalletTopUpOrders PRIMARY KEY,
  UserId NVARCHAR(450) NOT NULL, Amount DECIMAL(18,2) NOT NULL,
  Currency NVARCHAR(8) NOT NULL CONSTRAINT DF_WalletTopUpOrders_Currency DEFAULT N'IRR',
  Status NVARCHAR(24) NOT NULL CONSTRAINT DF_WalletTopUpOrders_Status DEFAULT N'PendingPayment',
  Authority NVARCHAR(80) NULL, ProviderReference NVARCHAR(160) NULL,
  CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_WalletTopUpOrders_CreatedAtUtc DEFAULT SYSUTCDATETIME(), PaidAtUtc DATETIME2 NULL,
  CONSTRAINT CK_WalletTopUpOrders_Amount CHECK (Amount >= 10000)
 );
 CREATE UNIQUE INDEX IX_WalletTopUpOrders_Authority ON dbo.WalletTopUpOrders(Authority) WHERE Authority IS NOT NULL;
 CREATE INDEX IX_WalletTopUpOrders_UserId_CreatedAtUtc ON dbo.WalletTopUpOrders(UserId, CreatedAtUtc);
END;
GO
IF OBJECT_ID(N'dbo.ReferralRedemptions', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.ReferralRedemptions (
  Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReferralRedemptions PRIMARY KEY,
  ReferrerUserId NVARCHAR(450) NOT NULL, ReferredUserId NVARCHAR(450) NOT NULL,
  Code NVARCHAR(24) NOT NULL, RewardPoints INT NOT NULL CONSTRAINT DF_ReferralRedemptions_RewardPoints DEFAULT 100,
  IsRewarded BIT NOT NULL CONSTRAINT DF_ReferralRedemptions_IsRewarded DEFAULT 0,
  CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_ReferralRedemptions_CreatedAtUtc DEFAULT SYSUTCDATETIME(), RewardedAtUtc DATETIME2 NULL,
  CONSTRAINT CK_ReferralRedemptions_NotSelf CHECK (ReferrerUserId <> ReferredUserId)
 );
 CREATE UNIQUE INDEX IX_ReferralRedemptions_ReferredUserId ON dbo.ReferralRedemptions(ReferredUserId);
 CREATE INDEX IX_ReferralRedemptions_ReferrerUserId ON dbo.ReferralRedemptions(ReferrerUserId);
END;
GO
IF OBJECT_ID(N'dbo.EmailCampaigns', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.EmailCampaigns (
  Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmailCampaigns PRIMARY KEY,
  Name NVARCHAR(160) NOT NULL, Subject NVARCHAR(180) NOT NULL, BodyText NVARCHAR(12000) NOT NULL,
  Status NVARCHAR(24) NOT NULL CONSTRAINT DF_EmailCampaigns_Status DEFAULT N'Draft',
  RecipientCount INT NOT NULL CONSTRAINT DF_EmailCampaigns_RecipientCount DEFAULT 0,
  SentCount INT NOT NULL CONSTRAINT DF_EmailCampaigns_SentCount DEFAULT 0,
  LastError NVARCHAR(2000) NOT NULL CONSTRAINT DF_EmailCampaigns_LastError DEFAULT N'',
  CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_EmailCampaigns_CreatedAtUtc DEFAULT SYSUTCDATETIME(), SentAtUtc DATETIME2 NULL
 );
 CREATE INDEX IX_EmailCampaigns_Status_CreatedAtUtc ON dbo.EmailCampaigns(Status, CreatedAtUtc);
END;
GO
