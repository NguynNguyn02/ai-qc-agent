-- Event store của base (chạy trên database AiQc_Events).
IF OBJECT_ID(N'dbo.StoredEvent', N'U') IS NULL
CREATE TABLE dbo.StoredEvent
(
    Id           UNIQUEIDENTIFIER NOT NULL,
    AggregateId  UNIQUEIDENTIFIER NOT NULL,
    Action       VARCHAR(100)     NULL,
    CreationDate DATETIME2        NOT NULL,
    Data         NVARCHAR(MAX)    NULL,
    [User]       NVARCHAR(255)    NULL,
    CONSTRAINT PK_StoredEvent PRIMARY KEY (Id)
);
GO
