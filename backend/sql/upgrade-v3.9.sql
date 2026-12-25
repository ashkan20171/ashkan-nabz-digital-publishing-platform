/* Nabz v3.9.0 - semantic search and grounded assistant index.
   Run after taking a full SQL Server backup. Safe to run more than once. */
IF OBJECT_ID(N'dbo.StoryEmbeddings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StoryEmbeddings
    (
        StoryId INT NOT NULL CONSTRAINT PK_StoryEmbeddings PRIMARY KEY,
        VectorJson NVARCHAR(MAX) NOT NULL,
        Model NVARCHAR(100) NOT NULL CONSTRAINT DF_StoryEmbeddings_Model DEFAULT N'text-embedding-3-small',
        IndexedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_StoryEmbeddings_IndexedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_StoryEmbeddings_Stories_StoryId FOREIGN KEY (StoryId)
            REFERENCES dbo.Stories(Id) ON DELETE CASCADE
    );
END;
GO
