/* Nabz v3.8.0 — commerce, payment, coupon, loyalty and AI configuration. Backup first. */
IF COL_LENGTH(N'dbo.AspNetUsers', N'SubscriptionExpiresAtUtc') IS NULL ALTER TABLE dbo.AspNetUsers ADD SubscriptionExpiresAtUtc datetime2 NULL;
IF COL_LENGTH(N'dbo.AspNetUsers', N'LoyaltyPoints') IS NULL ALTER TABLE dbo.AspNetUsers ADD LoyaltyPoints int NOT NULL CONSTRAINT DF_AspNetUsers_LoyaltyPoints DEFAULT(0);
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'Authority') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD Authority nvarchar(80) NULL;
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'CouponCode') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD CouponCode nvarchar(40) NULL;
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'DiscountAmount') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD DiscountAmount decimal(18,2) NOT NULL CONSTRAINT DF_MemberSubscriptionOrders_DiscountAmount DEFAULT(0);
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'DurationDays') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD DurationDays int NOT NULL CONSTRAINT DF_MemberSubscriptionOrders_DurationDays DEFAULT(30);
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'PaidAtUtc') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD PaidAtUtc datetime2 NULL;
IF COL_LENGTH(N'dbo.MemberSubscriptionOrders', N'ExpiresAtUtc') IS NULL ALTER TABLE dbo.MemberSubscriptionOrders ADD ExpiresAtUtc datetime2 NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MemberSubscriptionOrders_Authority' AND object_id=OBJECT_ID(N'dbo.MemberSubscriptionOrders')) CREATE UNIQUE INDEX IX_MemberSubscriptionOrders_Authority ON dbo.MemberSubscriptionOrders(Authority) WHERE Authority IS NOT NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_MemberSubscriptionOrders_CouponCode_Status' AND object_id=OBJECT_ID(N'dbo.MemberSubscriptionOrders')) CREATE INDEX IX_MemberSubscriptionOrders_CouponCode_Status ON dbo.MemberSubscriptionOrders(CouponCode,Status);
IF OBJECT_ID(N'dbo.PromotionCoupons', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.PromotionCoupons(Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PromotionCoupons PRIMARY KEY, Code nvarchar(40) NOT NULL, Title nvarchar(120) NOT NULL, DiscountPercent int NOT NULL, DiscountAmount decimal(18,2) NOT NULL, BonusDays int NOT NULL, MaxRedemptions int NULL, RedeemedCount int NOT NULL, StartsAtUtc datetime2 NULL, EndsAtUtc datetime2 NULL, PlanCode nvarchar(40) NULL, IsActive bit NOT NULL, CreatedAtUtc datetime2 NOT NULL);
 CREATE UNIQUE INDEX IX_PromotionCoupons_Code ON dbo.PromotionCoupons(Code);
END;
IF COL_LENGTH(N'dbo.PromotionCoupons', N'OwnerUserId') IS NULL ALTER TABLE dbo.PromotionCoupons ADD OwnerUserId nvarchar(450) NULL;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_PromotionCoupons_OwnerUserId' AND object_id=OBJECT_ID(N'dbo.PromotionCoupons')) CREATE INDEX IX_PromotionCoupons_OwnerUserId ON dbo.PromotionCoupons(OwnerUserId);
IF OBJECT_ID(N'dbo.CouponRedemptions', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.CouponRedemptions(Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CouponRedemptions PRIMARY KEY, CouponId int NOT NULL, UserId nvarchar(450) NOT NULL, OrderId bigint NOT NULL, RedeemedAtUtc datetime2 NOT NULL, CONSTRAINT FK_CouponRedemptions_PromotionCoupons_CouponId FOREIGN KEY(CouponId) REFERENCES dbo.PromotionCoupons(Id));
 CREATE UNIQUE INDEX IX_CouponRedemptions_CouponId_UserId ON dbo.CouponRedemptions(CouponId,UserId);
END;
IF OBJECT_ID(N'dbo.LoyaltyLedgerEntries', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.LoyaltyLedgerEntries(Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyLedgerEntries PRIMARY KEY, UserId nvarchar(450) NOT NULL, Points int NOT NULL, Reason nvarchar(40) NOT NULL, Description nvarchar(240) NOT NULL, OrderId bigint NULL, CreatedAtUtc datetime2 NOT NULL);
 CREATE INDEX IX_LoyaltyLedgerEntries_UserId_CreatedAtUtc ON dbo.LoyaltyLedgerEntries(UserId,CreatedAtUtc);
 CREATE UNIQUE INDEX IX_LoyaltyLedgerEntries_OrderId ON dbo.LoyaltyLedgerEntries(OrderId) WHERE OrderId IS NOT NULL;
END;
GO
