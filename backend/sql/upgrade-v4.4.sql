/* Ashkan Nabz v4.4.0 — support tickets and organization analytics
   Run after a full database backup. Safe to run once on v4.3.0 databases. */
IF OBJECT_ID(N'dbo.SupportTickets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTickets (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTickets PRIMARY KEY,
        UserId NVARCHAR(450) NOT NULL,
        TicketNumber NVARCHAR(24) NOT NULL,
        Subject NVARCHAR(180) NOT NULL,
        Category NVARCHAR(32) NOT NULL CONSTRAINT DF_SupportTickets_Category DEFAULT N'General',
        Priority NVARCHAR(16) NOT NULL CONSTRAINT DF_SupportTickets_Priority DEFAULT N'Normal',
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_SupportTickets_Status DEFAULT N'Open',
        CreatedAtUtc DATETIME2 NOT NULL,
        UpdatedAtUtc DATETIME2 NOT NULL,
        ClosedAtUtc DATETIME2 NULL
    );
    CREATE UNIQUE INDEX IX_SupportTickets_TicketNumber ON dbo.SupportTickets(TicketNumber);
    CREATE INDEX IX_SupportTickets_UserId_UpdatedAtUtc ON dbo.SupportTickets(UserId, UpdatedAtUtc);
END;
GO
IF OBJECT_ID(N'dbo.SupportTicketMessages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTicketMessages (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTicketMessages PRIMARY KEY,
        TicketId BIGINT NOT NULL,
        SenderUserId NVARCHAR(450) NOT NULL,
        SenderRole NVARCHAR(16) NOT NULL,
        Body NVARCHAR(5000) NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL,
        CONSTRAINT FK_SupportTicketMessages_SupportTickets_TicketId FOREIGN KEY(TicketId) REFERENCES dbo.SupportTickets(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_SupportTicketMessages_TicketId_CreatedAtUtc ON dbo.SupportTicketMessages(TicketId, CreatedAtUtc);
END;
GO
