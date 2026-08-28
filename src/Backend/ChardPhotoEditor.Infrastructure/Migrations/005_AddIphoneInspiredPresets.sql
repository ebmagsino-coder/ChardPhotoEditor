-- ChardPhotoEditor: Add iPhone-Inspired Built-In Presets
-- Version: 005
-- Description: Adds 7 presets inspired by the classic iPhone camera filter categories
-- (Vivid, Vivid Warm, Vivid Cool, Dramatic, Dramatic Warm, Dramatic Cool, Silvertone).
-- These are original ChardPhotoEditor values — no proprietary Apple data is copied.
-- Note: Mono and Noir equivalents already exist as Classic Monochrome and Noir Contrast.

USE ChardPhotoEditor;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @NewPresets TABLE (
        PresetId             UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Name                 NVARCHAR(100)    NOT NULL UNIQUE,
        AdjustmentValuesJson NVARCHAR(MAX)    NOT NULL
    );

    INSERT INTO @NewPresets (PresetId, Name, AdjustmentValuesJson)
    VALUES
        -- Vivid: punchy colors and contrast, balanced temperature
        ('88888888-8888-8888-8888-888888888801', N'Vivid',
         N'{"Contrast":18,"Saturation":25,"Exposure":4,"Highlights":-10,"Shadows":8,"Clarity":8}'),

        -- Vivid Warm: vivid colors with a warm golden push
        ('88888888-8888-8888-8888-888888888802', N'Vivid Warm',
         N'{"Contrast":18,"Saturation":22,"Exposure":4,"Highlights":-10,"Shadows":8,"Temperature":18,"Tint":4,"Clarity":6}'),

        -- Vivid Cool: vivid colors with a cool blue cast
        ('88888888-8888-8888-8888-888888888803', N'Vivid Cool',
         N'{"Contrast":18,"Saturation":22,"Exposure":4,"Highlights":-10,"Shadows":8,"Temperature":-16,"Tint":-3,"Clarity":6}'),

        -- Dramatic: strong contrast, slightly desaturated, deeper shadows
        ('88888888-8888-8888-8888-888888888804', N'Dramatic',
         N'{"Contrast":35,"Saturation":-10,"Highlights":-20,"Shadows":-15,"Clarity":14,"Dehaze":8}'),

        -- Dramatic Warm: dramatic look with warm undertone
        ('88888888-8888-8888-8888-888888888805', N'Dramatic Warm',
         N'{"Contrast":35,"Saturation":-8,"Highlights":-20,"Shadows":-15,"Temperature":14,"Tint":4,"Clarity":14,"Dehaze":8}'),

        -- Dramatic Cool: dramatic look with cool undertone
        ('88888888-8888-8888-8888-888888888806', N'Dramatic Cool',
         N'{"Contrast":35,"Saturation":-8,"Highlights":-20,"Shadows":-15,"Temperature":-14,"Tint":-3,"Clarity":14,"Dehaze":8}'),

        -- Silvertone: desaturated monochrome with slightly lifted shadows (silver gelatin look)
        ('88888888-8888-8888-8888-888888888807', N'Silvertone',
         N'{"Saturation":-100,"Contrast":12,"Highlights":-10,"Shadows":18,"Brightness":4,"Clarity":6}');

    -- Validate
    IF EXISTS (
        SELECT 1
        FROM @NewPresets AS c
        CROSS APPLY OPENJSON(c.AdjustmentValuesJson) AS j
        WHERE j.[key] NOT IN (
            'Exposure', 'Contrast', 'Saturation', 'Brightness', 'Temperature',
            'Tint', 'Highlights', 'Shadows', 'Sharpening', 'Vignette',
            'FilmGrain', 'Clarity', 'Texture', 'Dehaze'
        )
        OR TRY_CONVERT(FLOAT, j.[value]) IS NULL
        OR TRY_CONVERT(FLOAT, j.[value]) < -100
        OR TRY_CONVERT(FLOAT, j.[value]) > 100
    )
        THROW 51002, 'iPhone-inspired preset adjustment names/values must satisfy BR14 ranges.', 1;

    -- Insert only if they don't already exist (idempotent)
    INSERT INTO dbo.Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    SELECT p.PresetId, p.Name, 1, NULL, p.AdjustmentValuesJson, SYSDATETIMEOFFSET()
    FROM @NewPresets AS p
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Presets AS existing WHERE existing.PresetId = p.PresetId);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
