-- ChardPhotoEditor: Replace all built-in presets with iPhone-style filters only
-- Version: 006
-- The 9 classic iPhone camera filters: Vivid, Vivid Warm, Vivid Cool,
-- Dramatic, Dramatic Warm, Dramatic Cool, Mono, Silvertone, Noir

USE ChardPhotoEditor;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Remove all existing built-in presets
    DELETE FROM dbo.Presets WHERE IsBuiltIn = 1;

    -- Insert the 9 iPhone-style presets
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES
        -- Vivid: punchy colors and contrast
        ('A0000001-0001-0001-0001-000000000001', N'Vivid',
         1, NULL,
         N'{"Contrast":18,"Saturation":25,"Brilliance":15,"Highlights":-10,"Shadows":8}',
         SYSDATETIMEOFFSET()),

        -- Vivid Warm: vivid with golden warmth
        ('A0000001-0001-0001-0001-000000000002', N'Vivid Warm',
         1, NULL,
         N'{"Contrast":18,"Saturation":22,"Brilliance":15,"Highlights":-10,"Shadows":8,"Temperature":20,"Tint":4}',
         SYSDATETIMEOFFSET()),

        -- Vivid Cool: vivid with cool blue cast
        ('A0000001-0001-0001-0001-000000000003', N'Vivid Cool',
         1, NULL,
         N'{"Contrast":18,"Saturation":22,"Brilliance":15,"Highlights":-10,"Shadows":8,"Temperature":-18,"Tint":-3}',
         SYSDATETIMEOFFSET()),

        -- Dramatic: strong contrast, slightly desaturated, deep shadows
        ('A0000001-0001-0001-0001-000000000004', N'Dramatic',
         1, NULL,
         N'{"Contrast":35,"Saturation":-10,"Brilliance":20,"Highlights":-25,"Shadows":-20,"Definition":15}',
         SYSDATETIMEOFFSET()),

        -- Dramatic Warm: dramatic with warm undertone
        ('A0000001-0001-0001-0001-000000000005', N'Dramatic Warm',
         1, NULL,
         N'{"Contrast":35,"Saturation":-8,"Brilliance":20,"Highlights":-25,"Shadows":-20,"Temperature":16,"Tint":4,"Definition":15}',
         SYSDATETIMEOFFSET()),

        -- Dramatic Cool: dramatic with cool undertone
        ('A0000001-0001-0001-0001-000000000006', N'Dramatic Cool',
         1, NULL,
         N'{"Contrast":35,"Saturation":-8,"Brilliance":20,"Highlights":-25,"Shadows":-20,"Temperature":-16,"Tint":-3,"Definition":15}',
         SYSDATETIMEOFFSET()),

        -- Mono: clean black and white
        ('A0000001-0001-0001-0001-000000000007', N'Mono',
         1, NULL,
         N'{"Saturation":-100,"Contrast":10,"Brilliance":10}',
         SYSDATETIMEOFFSET()),

        -- Silvertone: silver gelatin monochrome with lifted shadows
        ('A0000001-0001-0001-0001-000000000008', N'Silvertone',
         1, NULL,
         N'{"Saturation":-100,"Contrast":12,"Highlights":-10,"Shadows":20,"Brightness":5,"Brilliance":8}',
         SYSDATETIMEOFFSET()),

        -- Noir: dramatic high-contrast black and white
        ('A0000001-0001-0001-0001-000000000009', N'Noir',
         1, NULL,
         N'{"Saturation":-100,"Contrast":40,"Highlights":-20,"Shadows":-30,"BlackPoint":15,"Brilliance":15,"Vignette":20}',
         SYSDATETIMEOFFSET());

    -- Verify exactly 9
    IF (SELECT COUNT(*) FROM dbo.Presets WHERE IsBuiltIn = 1) <> 9
        THROW 51000, 'Expected exactly 9 iPhone-style built-in presets.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
