-- ChardPhotoEditor: Calibrated iPhone-style built-in presets
-- Version: 007
-- Supersedes 006. Refines values now that Black Point behaves like iPhone
-- (positive = deeper blacks) and Vibrance no longer collapses to greyscale.
-- Self-contained: safe to run whether or not 006 was applied.
--
-- These are original ChardPhotoEditor values tuned to approximate the visual
-- direction of Apple's filter names. Apple's algorithms are not published, so
-- these are approximations rather than exact reproductions.

USE ChardPhotoEditor;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DELETE FROM dbo.Presets WHERE IsBuiltIn = 1;

    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES
        -- Vivid: rich colour and contrast. Leans on Vibrance so skin tones survive
        -- the boost, with Saturation doing less of the work.
        ('A0000001-0001-0001-0001-000000000001', N'Vivid',
         1, NULL,
         N'{"Saturation":14,"Vibrance":28,"Contrast":16,"Brilliance":12,"Highlights":-12,"Shadows":10}',
         SYSDATETIMEOFFSET()),

        ('A0000001-0001-0001-0001-000000000002', N'Vivid Warm',
         1, NULL,
         N'{"Saturation":12,"Vibrance":26,"Contrast":16,"Brilliance":12,"Highlights":-12,"Shadows":10,"Temperature":20,"Tint":5}',
         SYSDATETIMEOFFSET()),

        ('A0000001-0001-0001-0001-000000000003', N'Vivid Cool',
         1, NULL,
         N'{"Saturation":12,"Vibrance":26,"Contrast":16,"Brilliance":12,"Highlights":-12,"Shadows":10,"Temperature":-18,"Tint":-4}',
         SYSDATETIMEOFFSET()),

        -- Dramatic: heavy contrast with genuinely deep shadows. Brilliance removed
        -- because lifting darks worked against the deep-shadow look.
        ('A0000001-0001-0001-0001-000000000004', N'Dramatic',
         1, NULL,
         N'{"Contrast":40,"Highlights":-22,"Shadows":-26,"BlackPoint":10,"Definition":20,"Saturation":-8}',
         SYSDATETIMEOFFSET()),

        ('A0000001-0001-0001-0001-000000000005', N'Dramatic Warm',
         1, NULL,
         N'{"Contrast":40,"Highlights":-22,"Shadows":-26,"BlackPoint":10,"Definition":20,"Saturation":-6,"Temperature":18,"Tint":5}',
         SYSDATETIMEOFFSET()),

        ('A0000001-0001-0001-0001-000000000006', N'Dramatic Cool',
         1, NULL,
         N'{"Contrast":40,"Highlights":-22,"Shadows":-26,"BlackPoint":10,"Definition":20,"Saturation":-6,"Temperature":-18,"Tint":-4}',
         SYSDATETIMEOFFSET()),

        -- Mono: neutral black and white with clean tonal separation.
        ('A0000001-0001-0001-0001-000000000007', N'Mono',
         1, NULL,
         N'{"Saturation":-100,"Contrast":12,"Brilliance":10,"Highlights":-8}',
         SYSDATETIMEOFFSET()),

        -- Silvertone: softer, silvery monochrome. Negative Black Point holds the
        -- shadows at charcoal rather than true black, which is what gives the sheen.
        ('A0000001-0001-0001-0001-000000000008', N'Silvertone',
         1, NULL,
         N'{"Saturation":-100,"Contrast":-6,"Highlights":-12,"Shadows":22,"BlackPoint":-16,"Brightness":6,"Brilliance":8}',
         SYSDATETIMEOFFSET()),

        -- Noir: hard monochrome with crushed blacks and edge darkening.
        ('A0000001-0001-0001-0001-000000000009', N'Noir',
         1, NULL,
         N'{"Saturation":-100,"Contrast":42,"Highlights":-12,"Shadows":-28,"BlackPoint":22,"Definition":14,"Vignette":22}',
         SYSDATETIMEOFFSET());

    IF (SELECT COUNT(*) FROM dbo.Presets WHERE IsBuiltIn = 1) <> 9
        THROW 51000, 'Expected exactly 9 iPhone-style built-in presets.', 1;

    -- Guard: every value must be a known adjustment within range
    IF EXISTS (
        SELECT 1
        FROM dbo.Presets AS p
        CROSS APPLY OPENJSON(p.AdjustmentValuesJson) AS j
        WHERE p.IsBuiltIn = 1
          AND (j.[key] NOT IN (
                'Exposure','Brilliance','Highlights','Shadows','Contrast','Brightness','BlackPoint',
                'Saturation','Vibrance','Temperature','Tint',
                'Sharpening','Definition','NoiseReduction','Vignette',
                'FilmGrain','Clarity','Texture','Dehaze')
            OR TRY_CONVERT(FLOAT, j.[value]) IS NULL
            OR TRY_CONVERT(FLOAT, j.[value]) < -100
            OR TRY_CONVERT(FLOAT, j.[value]) > 100)
    )
        THROW 51001, 'Preset adjustment names/values failed validation.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
