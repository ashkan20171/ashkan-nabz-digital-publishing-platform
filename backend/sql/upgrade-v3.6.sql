/* Nabz v3.6.0 — run once after a full database backup. */
IF OBJECT_ID('dbo.Polls','U') IS NULL
BEGIN
 CREATE TABLE dbo.Polls(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Polls PRIMARY KEY,
  Question nvarchar(240) NOT NULL,
  IsActive bit NOT NULL CONSTRAINT DF_Polls_IsActive DEFAULT(0),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Polls_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  EndsAtUtc datetime2 NULL
 );
 CREATE INDEX IX_Polls_IsActive_EndsAtUtc ON dbo.Polls(IsActive,EndsAtUtc);
END;
IF OBJECT_ID('dbo.PollOptions','U') IS NULL
BEGIN
 CREATE TABLE dbo.PollOptions(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PollOptions PRIMARY KEY,
  PollId int NOT NULL,
  Text nvarchar(180) NOT NULL,
  SortOrder int NOT NULL CONSTRAINT DF_PollOptions_SortOrder DEFAULT(0),
  CONSTRAINT FK_PollOptions_Polls_PollId FOREIGN KEY(PollId) REFERENCES dbo.Polls(Id) ON DELETE CASCADE
 );
END;
IF OBJECT_ID('dbo.PollVotes','U') IS NULL
BEGIN
 CREATE TABLE dbo.PollVotes(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PollVotes PRIMARY KEY,
  PollId int NOT NULL,
  PollOptionId int NOT NULL,
  VisitorKeyHash nvarchar(64) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PollVotes_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_PollVotes_Polls_PollId FOREIGN KEY(PollId) REFERENCES dbo.Polls(Id),
  CONSTRAINT FK_PollVotes_PollOptions_PollOptionId FOREIGN KEY(PollOptionId) REFERENCES dbo.PollOptions(Id)
 );
 CREATE UNIQUE INDEX IX_PollVotes_PollId_VisitorKeyHash ON dbo.PollVotes(PollId,VisitorKeyHash);
 CREATE INDEX IX_PollVotes_PollId_PollOptionId ON dbo.PollVotes(PollId,PollOptionId);
END;
GO
