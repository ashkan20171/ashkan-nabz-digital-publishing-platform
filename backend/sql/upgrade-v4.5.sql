/* Ashkan Nabz v4.5.0 — private support attachments and transactional email queue.
   Run after a full database backup. Safe to run once on v4.4.0 databases. */
IF OBJECT_ID(N'dbo.SupportTicketAttachments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTicketAttachments (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTicketAttachments PRIMARY KEY,
        TicketId BIGINT NOT NULL,
        UploadedByUserId NVARCHAR(450) NOT NULL,
        OriginalFileName NVARCHAR(180) NOT NULL,
        StoredFileName NVARCHAR(120) NOT NULL,
        ContentType NVARCHAR(100) NOT NULL,
        SizeBytes BIGINT NOT NULL,
        CreatedAtUtc DATETIME2 NOT NULL,
        CONSTRAINT FK_SupportTicketAttachments_SupportTickets_TicketId FOREIGN KEY(TicketId)
            REFERENCES dbo.SupportTickets(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_SupportTicketAttachments_TicketId_CreatedAtUtc
        ON dbo.SupportTicketAttachments(TicketId, CreatedAtUtc);
END;
GO
/* BackgroundJobs already exists in v4.4.0. No new columns are required for
   SendTransactionalEmail jobs; the existing retry fields are reused. */
