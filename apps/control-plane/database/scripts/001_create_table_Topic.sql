-- Chạy trên database AiQc. Bảng mẫu Topic. Mọi bảng nghiệp vụ đều có 4 cột audit: CreatedBy, CreatedDate, ModifiedBy, ModifiedDate.
IF OBJECT_ID(N'dbo.Topic', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Topic
    (
        Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Topic_Id DEFAULT (NEWID()),
        Name         NVARCHAR(255)    NOT NULL,
        Description  NVARCHAR(1000)   NULL,
        DisplayOrder INT              NOT NULL CONSTRAINT DF_Topic_DisplayOrder DEFAULT (0),
        CreatedBy    UNIQUEIDENTIFIER NULL,
        CreatedDate  DATETIME2        NOT NULL CONSTRAINT DF_Topic_CreatedDate DEFAULT (GETDATE()),
        ModifiedBy   UNIQUEIDENTIFIER NULL,
        ModifiedDate DATETIME2        NULL,
        CONSTRAINT PK_Topic PRIMARY KEY (Id),
        CONSTRAINT UQ_Topic_Name UNIQUE (Name)
    );
END
GO
