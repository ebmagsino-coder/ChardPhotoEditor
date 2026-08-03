-- ChardPhotoEditor Built-In Preset Catalog Replacement Rollback
-- Restores the exact built-in rows captured before migration 004.
-- Custom user presets are never modified. Safe to rerun while the backup exists.

USE ChardPhotoEditor;
GO

SET XACT_ABORT ON;

IF OBJECT_ID('dbo.PresetCatalogBackup004', 'U') IS NULL
    THROW 51010, 'PresetCatalogBackup004 does not exist; migration 004 cannot be rolled back safely.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DELETE FROM dbo.Presets WHERE IsBuiltIn = 1;

    INSERT INTO dbo.Presets
        (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt
    FROM dbo.PresetCatalogBackup004;

    IF (SELECT COUNT(*) FROM dbo.Presets WHERE IsBuiltIn = 1)
       <> (SELECT COUNT(*) FROM dbo.PresetCatalogBackup004 WHERE IsBuiltIn = 1)
        THROW 51011, 'Preset catalog rollback row count validation failed.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
