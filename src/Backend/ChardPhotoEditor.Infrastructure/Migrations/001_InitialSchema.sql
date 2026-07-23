-- ChardPhotoEditor Initial Schema
-- Version: 001
-- Description: Creates Users, Sessions, Photos, EditHistoryEntries, and Presets tables.

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'ChardPhotoEditor')
BEGIN
    CREATE DATABASE ChardPhotoEditor;
END
GO

USE ChardPhotoEditor;
GO

-- Users table (AUTH-1, AUTH-2, BR10)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        UserId              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Email               NVARCHAR(256)    NOT NULL UNIQUE,
        PasswordHash        NVARCHAR(512)    NOT NULL,
        CreatedAt           DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        FailedLoginAttempts INT              NOT NULL DEFAULT 0,
        LockedUntil         DATETIMEOFFSET   NULL
    );
END
GO

-- Sessions table (custom auth, BR10.1-BR10.2)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Sessions')
BEGIN
    CREATE TABLE Sessions (
        Token      NVARCHAR(256)    NOT NULL PRIMARY KEY,
        UserId     UNIQUEIDENTIFIER NOT NULL REFERENCES Users(UserId),
        ExpiresAt  DATETIMEOFFSET   NOT NULL
    );

    CREATE INDEX IX_Sessions_UserId ON Sessions(UserId);
END
GO

-- Photos table (LIB-1, LIB-2, LIB-3, NFR3.1)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Photos')
BEGIN
    CREATE TABLE Photos (
        PhotoId              UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        OwnerUserId          UNIQUEIDENTIFIER NOT NULL REFERENCES Users(UserId),
        OriginalImageData    VARBINARY(MAX)   NOT NULL,
        OriginalContentType  NVARCHAR(50)     NOT NULL,
        OriginalFileName     NVARCHAR(256)    NOT NULL,
        UploadedAt           DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        ThumbnailData        VARBINARY(MAX)   NOT NULL,
        CurrentEditStateJson NVARCHAR(MAX)    NULL
    );

    CREATE INDEX IX_Photos_OwnerUserId ON Photos(OwnerUserId);
END
GO

-- EditHistoryEntries table (ADJ-5, BR7 delta-based undo/redo)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EditHistoryEntries')
BEGIN
    CREATE TABLE EditHistoryEntries (
        EntryId           UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        PhotoId           UNIQUEIDENTIFIER NOT NULL REFERENCES Photos(PhotoId),
        SequenceNumber    INT              NOT NULL,
        ChangeType        INT              NOT NULL,
        DeltaPayload      NVARCHAR(MAX)    NOT NULL,
        CreatedAt         DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET(),
        IsCurrentPosition BIT              NOT NULL DEFAULT 0
    );

    CREATE INDEX IX_EditHistoryEntries_PhotoId ON EditHistoryEntries(PhotoId);
    CREATE UNIQUE INDEX UQ_EditHistoryEntries_PhotoSeq ON EditHistoryEntries(PhotoId, SequenceNumber);
END
GO

-- Presets table (PRESET-1..6, BR4-BR6)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Presets')
BEGIN
    CREATE TABLE Presets (
        PresetId             UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Name                 NVARCHAR(100)    NOT NULL,
        IsBuiltIn            BIT              NOT NULL DEFAULT 0,
        OwnerUserId          UNIQUEIDENTIFIER NULL REFERENCES Users(UserId),
        AdjustmentValuesJson NVARCHAR(MAX)    NOT NULL,
        CreatedAt            DATETIMEOFFSET   NOT NULL DEFAULT SYSDATETIMEOFFSET()
    );

    CREATE INDEX IX_Presets_OwnerUserId ON Presets(OwnerUserId);
END
GO
