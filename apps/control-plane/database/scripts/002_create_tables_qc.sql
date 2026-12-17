-- Bảng AI QC v0.1 (Mục 11): QcProject, QcEnvironment, TestRun, TestAttempt, Evidence, QcAuditEvent, ModelInvocationAudit.
-- Entity nghiệp vụ có 4 cột audit theo quy ước của base.
IF OBJECT_ID(N'dbo.QcProject', N'U') IS NULL
CREATE TABLE dbo.QcProject
(
    Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_QcProject_Id DEFAULT (NEWID()),
    TenantId     NVARCHAR(64)     NOT NULL CONSTRAINT DF_QcProject_TenantId DEFAULT (N'local'),
    Name         NVARCHAR(255)    NOT NULL,
    Description  NVARCHAR(1000)   NULL,
    CreatedBy    UNIQUEIDENTIFIER NULL,
    CreatedDate  DATETIME2        NOT NULL CONSTRAINT DF_QcProject_CreatedDate DEFAULT (GETDATE()),
    ModifiedBy   UNIQUEIDENTIFIER NULL,
    ModifiedDate DATETIME2        NULL,
    CONSTRAINT PK_QcProject PRIMARY KEY (Id),
    CONSTRAINT UQ_QcProject_Tenant_Name UNIQUE (TenantId, Name)
);
GO

IF OBJECT_ID(N'dbo.QcEnvironment', N'U') IS NULL
CREATE TABLE dbo.QcEnvironment
(
    Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_QcEnvironment_Id DEFAULT (NEWID()),
    ProjectId     UNIQUEIDENTIFIER NOT NULL,
    Name          NVARCHAR(100)    NOT NULL,
    BaseUrl       NVARCHAR(500)    NOT NULL,
    AllowedHosts  NVARCHAR(1000)   NOT NULL,
    AllowWrite    BIT              NOT NULL CONSTRAINT DF_QcEnvironment_AllowWrite DEFAULT (0),
    PolicyVersion NVARCHAR(50)     NOT NULL CONSTRAINT DF_QcEnvironment_PolicyVersion DEFAULT (N'policy-v1'),
    SecretRef     NVARCHAR(255)    NULL,
    CreatedBy     UNIQUEIDENTIFIER NULL,
    CreatedDate   DATETIME2        NOT NULL CONSTRAINT DF_QcEnvironment_CreatedDate DEFAULT (GETDATE()),
    ModifiedBy    UNIQUEIDENTIFIER NULL,
    ModifiedDate  DATETIME2        NULL,
    CONSTRAINT PK_QcEnvironment PRIMARY KEY (Id),
    CONSTRAINT FK_QcEnvironment_Project FOREIGN KEY (ProjectId) REFERENCES dbo.QcProject (Id),
    CONSTRAINT UQ_QcEnvironment_Project_Name UNIQUE (ProjectId, Name)
);
GO

IF OBJECT_ID(N'dbo.TestRun', N'U') IS NULL
CREATE TABLE dbo.TestRun
(
    Id             UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_TestRun_Id DEFAULT (NEWID()),
    ProjectId      UNIQUEIDENTIFIER NOT NULL,
    EnvironmentId  UNIQUEIDENTIFIER NOT NULL,
    JourneyId      NVARCHAR(64)     NOT NULL,
    JourneyVersion INT              NOT NULL,
    Purpose        NVARCHAR(32)     NOT NULL,
    Build          NVARCHAR(100)    NULL,
    Status         NVARCHAR(20)     NOT NULL,
    Verdict        NVARCHAR(20)     NULL,
    JourneySha256  NVARCHAR(64)     NOT NULL,
    OracleSha256   NVARCHAR(64)     NOT NULL,
    FixtureSha256  NVARCHAR(64)     NOT NULL,
    IdempotencyKey NVARCHAR(100)    NULL,
    FinishedDate   DATETIME2        NULL,
    CreatedBy      UNIQUEIDENTIFIER NULL,
    CreatedDate    DATETIME2        NOT NULL CONSTRAINT DF_TestRun_CreatedDate DEFAULT (GETDATE()),
    ModifiedBy     UNIQUEIDENTIFIER NULL,
    ModifiedDate   DATETIME2        NULL,
    CONSTRAINT PK_TestRun PRIMARY KEY (Id),
    CONSTRAINT FK_TestRun_Project FOREIGN KEY (ProjectId) REFERENCES dbo.QcProject (Id),
    CONSTRAINT FK_TestRun_Environment FOREIGN KEY (EnvironmentId) REFERENCES dbo.QcEnvironment (Id)
);
GO
SET QUOTED_IDENTIFIER ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TestRun_Project_Idempotency')
    CREATE UNIQUE INDEX UX_TestRun_Project_Idempotency ON dbo.TestRun (ProjectId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.TestAttempt', N'U') IS NULL
CREATE TABLE dbo.TestAttempt
(
    Id                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_TestAttempt_Id DEFAULT (NEWID()),
    RunId               UNIQUEIDENTIFIER NOT NULL,
    AttemptNo           INT              NOT NULL,
    Status              NVARCHAR(20)     NOT NULL,
    Verdict             NVARCHAR(20)     NULL,
    Error               NVARCHAR(2000)   NULL,
    LeaseExpiresAt      DATETIME2        NULL,
    StartedDate         DATETIME2        NULL,
    FinishedDate        DATETIME2        NULL,
    CasesJson           NVARCHAR(MAX)    NULL,
    AssertionsJson      NVARCHAR(MAX)    NULL,
    StepsJson           NVARCHAR(MAX)    NULL,
    BlockedRequestsJson NVARCHAR(MAX)    NULL,
    CONSTRAINT PK_TestAttempt PRIMARY KEY (Id),
    CONSTRAINT FK_TestAttempt_Run FOREIGN KEY (RunId) REFERENCES dbo.TestRun (Id),
    CONSTRAINT UQ_TestAttempt_Run_No UNIQUE (RunId, AttemptNo)
);
GO

IF OBJECT_ID(N'dbo.Evidence', N'U') IS NULL
CREATE TABLE dbo.Evidence
(
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Evidence_Id DEFAULT (NEWID()),
    AttemptId   UNIQUEIDENTIFIER NOT NULL,
    Name        NVARCHAR(200)    NOT NULL,
    CaseId      NVARCHAR(64)     NULL,
    ObjectKey   NVARCHAR(500)    NOT NULL,
    Sha256      NVARCHAR(64)     NOT NULL,
    Bytes       BIGINT           NOT NULL,
    ContentType NVARCHAR(100)    NOT NULL,
    Redaction   NVARCHAR(50)     NOT NULL,
    RetainUntil DATETIME2        NOT NULL,
    CONSTRAINT PK_Evidence PRIMARY KEY (Id),
    CONSTRAINT FK_Evidence_Attempt FOREIGN KEY (AttemptId) REFERENCES dbo.TestAttempt (Id),
    CONSTRAINT UQ_Evidence_ObjectKey UNIQUE (ObjectKey)
);
GO

IF OBJECT_ID(N'dbo.QcAuditEvent', N'U') IS NULL
CREATE TABLE dbo.QcAuditEvent
(
    Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_QcAuditEvent_Id DEFAULT (NEWID()),
    Actor         NVARCHAR(255)    NOT NULL,
    Action        NVARCHAR(100)    NOT NULL,
    Resource      NVARCHAR(255)    NOT NULL,
    CorrelationId NVARCHAR(100)    NULL,
    Detail        NVARCHAR(2000)   NULL,
    At            DATETIME2        NOT NULL,
    CONSTRAINT PK_QcAuditEvent PRIMARY KEY (Id)
);
GO

IF OBJECT_ID(N'dbo.ModelInvocationAudit', N'U') IS NULL
CREATE TABLE dbo.ModelInvocationAudit
(
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ModelInvocationAudit_Id DEFAULT (NEWID()),
    RequestId   NVARCHAR(100)    NOT NULL,
    RunId       UNIQUEIDENTIFIER NULL,
    TaskType    NVARCHAR(50)     NOT NULL,
    Provider    NVARCHAR(50)     NOT NULL,
    Model       NVARCHAR(100)    NULL,
    Status      NVARCHAR(30)     NOT NULL,
    LatencyMs   BIGINT           NOT NULL,
    UsageTokens BIGINT           NULL,
    At          DATETIME2        NOT NULL,
    CONSTRAINT PK_ModelInvocationAudit PRIMARY KEY (Id)
);
GO
