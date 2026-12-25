/* Ashkan Nabz v4.3.0 upgrade. Backup database before execution. */
IF COL_LENGTH('dbo.SubscriptionGroupMembers','OrganizationRole') IS NULL
    ALTER TABLE dbo.SubscriptionGroupMembers ADD OrganizationRole nvarchar(24) NOT NULL CONSTRAINT DF_SubscriptionGroupMembers_OrganizationRole DEFAULT N'Member';
IF OBJECT_ID(N'dbo.OrganizationInvitations',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.OrganizationInvitations(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrganizationInvitations PRIMARY KEY,
  GroupId int NOT NULL, Email nvarchar(254) NOT NULL, TokenHash nvarchar(64) NOT NULL,
  Status nvarchar(24) NOT NULL CONSTRAINT DF_OrganizationInvitations_Status DEFAULT N'Pending',
  OrganizationRole nvarchar(24) NOT NULL CONSTRAINT DF_OrganizationInvitations_Role DEFAULT N'Member',
  InvitedByUserId nvarchar(450) NOT NULL, ExpiresAtUtc datetime2 NOT NULL,
  CreatedAtUtc datetime2 NOT NULL, AcceptedAtUtc datetime2 NULL,
  CONSTRAINT FK_OrganizationInvitations_SubscriptionGroups_GroupId FOREIGN KEY(GroupId) REFERENCES dbo.SubscriptionGroups(Id) ON DELETE CASCADE
 );
 CREATE UNIQUE INDEX IX_OrganizationInvitations_TokenHash ON dbo.OrganizationInvitations(TokenHash);
 CREATE INDEX IX_OrganizationInvitations_GroupId_Email_Status ON dbo.OrganizationInvitations(GroupId,Email,Status);
END;
IF OBJECT_ID(N'dbo.OrganizationInvoices',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.OrganizationInvoices(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrganizationInvoices PRIMARY KEY,
  GroupId int NULL, OrderId bigint NOT NULL, InvoiceNumber nvarchar(40) NOT NULL,
  OwnerUserId nvarchar(450) NOT NULL, CustomerName nvarchar(160) NOT NULL, CustomerEmail nvarchar(254) NOT NULL,
  Description nvarchar(120) NOT NULL, Subtotal decimal(18,2) NOT NULL, DiscountAmount decimal(18,2) NOT NULL,
  TotalAmount decimal(18,2) NOT NULL, Currency nvarchar(8) NOT NULL, Status nvarchar(24) NOT NULL,
  IssuedAtUtc datetime2 NOT NULL,
  CONSTRAINT FK_OrganizationInvoices_SubscriptionGroups_GroupId FOREIGN KEY(GroupId) REFERENCES dbo.SubscriptionGroups(Id) ON DELETE SET NULL,
  CONSTRAINT FK_OrganizationInvoices_MemberSubscriptionOrders_OrderId FOREIGN KEY(OrderId) REFERENCES dbo.MemberSubscriptionOrders(Id)
 );
 CREATE UNIQUE INDEX IX_OrganizationInvoices_OrderId ON dbo.OrganizationInvoices(OrderId);
 CREATE UNIQUE INDEX IX_OrganizationInvoices_InvoiceNumber ON dbo.OrganizationInvoices(InvoiceNumber);
 CREATE INDEX IX_OrganizationInvoices_OwnerUserId_IssuedAtUtc ON dbo.OrganizationInvoices(OwnerUserId,IssuedAtUtc);
END;
GO
