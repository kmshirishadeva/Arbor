-- ArborDb schema for hierarchical Items
-- Creates:
--   - Database: ArborDb
--   - Table: dbo.Items (self-referencing parent/child)

SET NOCOUNT ON;

IF DB_ID(N'ArborDb') IS NULL
BEGIN
    CREATE DATABASE [ArborDb];
END
GO

USE [ArborDb];
GO

IF OBJECT_ID(N'dbo.Items', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Items
    (
        Id INT IDENTITY(1, 1) NOT NULL,
        Name NVARCHAR(200) NOT NULL,
        Weight FLOAT NOT NULL,
        ParentId INT NULL,
        CONSTRAINT PK_Items PRIMARY KEY (Id)
    );

    ALTER TABLE dbo.Items
    ADD CONSTRAINT CK_Items_Weight_Positive CHECK ([Weight] > 0);

    ALTER TABLE dbo.Items
    ADD CONSTRAINT FK_Items_Items_ParentId
        FOREIGN KEY (ParentId) REFERENCES dbo.Items(Id)
        ON DELETE NO ACTION;

    CREATE INDEX IX_Items_ParentId ON dbo.Items(ParentId);
END
GO

