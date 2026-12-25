/* Ashkan Nabz v4.0.0 — family and organization subscription groups.
   Back up NabzDb before running. Execute once against the existing database. */
IF OBJECT_ID(N'dbo.SubscriptionGroups', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionGroups (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionGroups PRIMARY KEY,
        OwnerUserId NVARCHAR(450) NOT NULL,
        Name NVARCHAR(120) NOT NULL,
        GroupType NVARCHAR(24) NOT NULL CONSTRAINT DF_SubscriptionGroups_GroupType DEFAULT N'Family',
        MaxMembers INT NOT NULL CONSTRAINT DF_SubscriptionGroups_MaxMembers DEFAULT 5,
        IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionGroups_IsActive DEFAULT 1,
        CreatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_SubscriptionGroups_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_SubscriptionGroups_GroupType CHECK (GroupType IN (N'Family', N'Organization')),
        CONSTRAINT CK_SubscriptionGroups_MaxMembers CHECK (MaxMembers BETWEEN 2 AND 20)
    );
    CREATE UNIQUE INDEX IX_SubscriptionGroups_OwnerUserId_Active ON dbo.SubscriptionGroups(OwnerUserId) WHERE IsActive = 1;
END;
GO
IF OBJECT_ID(N'dbo.SubscriptionGroupMembers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SubscriptionGroupMembers (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SubscriptionGroupMembers PRIMARY KEY,
        GroupId INT NOT NULL,
        UserId NVARCHAR(450) NOT NULL,
        AddedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_SubscriptionGroupMembers_AddedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_SubscriptionGroupMembers_SubscriptionGroups FOREIGN KEY (GroupId) REFERENCES dbo.SubscriptionGroups(Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_SubscriptionGroupMembers_UserId ON dbo.SubscriptionGroupMembers(UserId);
    CREATE INDEX IX_SubscriptionGroupMembers_GroupId ON dbo.SubscriptionGroupMembers(GroupId);
END;
GO
