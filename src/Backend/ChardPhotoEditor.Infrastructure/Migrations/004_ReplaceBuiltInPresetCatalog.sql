-- ChardPhotoEditor Built-In Preset Catalog Replacement
-- Version: 004
-- Replaces built-in rows only with the researched 15-preset catalog (BR14).
-- Custom user presets are never modified. The pre-migration built-in catalog is
-- backed up once so 004_ReplaceBuiltInPresetCatalog.rollback.sql can restore it.

USE ChardPhotoEditor;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID('dbo.PresetCatalogBackup004', 'U') IS NULL
    BEGIN
        CREATE TABLE dbo.PresetCatalogBackup004 (
            PresetId             UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
            Name                 NVARCHAR(100)    NOT NULL,
            IsBuiltIn            BIT              NOT NULL,
            OwnerUserId          UNIQUEIDENTIFIER NULL,
            AdjustmentValuesJson NVARCHAR(MAX)    NOT NULL,
            CreatedAt            DATETIMEOFFSET   NOT NULL
        );
    END;

    -- Capture the original built-in catalog exactly once. Keeping this table makes
    -- both forward and rollback scripts safe to rerun.
    IF NOT EXISTS (SELECT 1 FROM dbo.PresetCatalogBackup004)
    BEGIN
        INSERT INTO dbo.PresetCatalogBackup004
            (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
        SELECT PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt
        FROM dbo.Presets
        WHERE IsBuiltIn = 1;
    END;

    DECLARE @Catalog TABLE (
        PresetId             UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        Name                 NVARCHAR(100)    NOT NULL UNIQUE,
        AdjustmentValuesJson NVARCHAR(MAX)    NOT NULL
    );

    INSERT INTO @Catalog (PresetId, Name, AdjustmentValuesJson)
    VALUES
        ('11111111-1111-1111-1111-111111111111', N'Clean Pop',
         N'{"Exposure":6,"Contrast":10,"Saturation":8,"Highlights":-8,"Shadows":10,"Clarity":6}'),
        ('22222222-2222-2222-2222-222222222222', N'Bright and Airy',
         N'{"Exposure":18,"Brightness":10,"Contrast":-12,"Highlights":-18,"Shadows":28,"Saturation":-6,"Temperature":6,"Clarity":-5}'),
        ('33333333-3333-3333-3333-333333333333', N'Soft Portrait',
         N'{"Exposure":8,"Contrast":-8,"Highlights":-20,"Shadows":18,"Temperature":8,"Tint":4,"Saturation":-5,"Texture":-15,"Clarity":-8,"Vignette":8}'),
        ('44444444-4444-4444-4444-444444444444', N'Golden Hour',
         N'{"Exposure":5,"Contrast":10,"Highlights":-18,"Shadows":8,"Temperature":28,"Tint":5,"Saturation":12,"Dehaze":6}'),
        ('55555555-5555-5555-5555-555555555555', N'Alpine Crisp',
         N'{"Exposure":4,"Contrast":18,"Highlights":-25,"Shadows":20,"Saturation":14,"Temperature":-4,"Dehaze":18,"Clarity":16,"Texture":10}'),
        ('66666666-6666-6666-6666-666666666601', N'Coastal Cool',
         N'{"Exposure":8,"Contrast":8,"Highlights":-20,"Shadows":16,"Temperature":-18,"Tint":-3,"Saturation":-4,"Dehaze":8,"Clarity":8}'),
        ('66666666-6666-6666-6666-666666666602', N'Cinematic Teal',
         N'{"Contrast":24,"Highlights":-22,"Shadows":-24,"Temperature":-14,"Tint":-4,"Saturation":-6,"Clarity":10,"Dehaze":8,"Vignette":20,"FilmGrain":8}'),
        ('66666666-6666-6666-6666-666666666603', N'Moody Ember',
         N'{"Exposure":-6,"Contrast":28,"Highlights":-28,"Shadows":-18,"Temperature":18,"Tint":6,"Saturation":-8,"Dehaze":12,"Vignette":24,"FilmGrain":10}'),
        ('66666666-6666-6666-6666-666666666604', N'Analog Fade',
         N'{"Contrast":-22,"Highlights":-12,"Shadows":26,"Saturation":-18,"Temperature":10,"Tint":4,"Dehaze":-14,"Clarity":-8,"Texture":-10,"FilmGrain":18,"Vignette":10}'),
        ('66666666-6666-6666-6666-666666666605', N'Vintage Grain',
         N'{"Contrast":6,"Highlights":-14,"Shadows":14,"Saturation":-22,"Temperature":20,"Tint":5,"Dehaze":-6,"FilmGrain":28,"Vignette":16,"Clarity":-4}'),
        ('66666666-6666-6666-6666-666666666606', N'Classic Monochrome',
         N'{"Saturation":-100,"Contrast":20,"Highlights":-18,"Shadows":12,"Clarity":12,"Texture":8,"FilmGrain":10}'),
        ('77777777-7777-7777-7777-777777777701', N'Noir Contrast',
         N'{"Saturation":-100,"Exposure":-4,"Contrast":42,"Highlights":-30,"Shadows":-28,"Clarity":22,"Sharpening":15,"FilmGrain":22,"Vignette":32}'),
        ('77777777-7777-7777-7777-777777777702', N'Tokyo Neon',
         N'{"Exposure":-4,"Contrast":30,"Highlights":-24,"Shadows":-18,"Temperature":-18,"Tint":10,"Saturation":22,"Dehaze":16,"Clarity":18,"Vignette":18}'),
        ('77777777-7777-7777-7777-777777777703', N'Kyoto Quiet',
         N'{"Exposure":8,"Contrast":-14,"Highlights":-24,"Shadows":24,"Temperature":5,"Tint":-3,"Saturation":-20,"Clarity":-10,"Texture":-8,"Dehaze":-6}'),
        ('77777777-7777-7777-7777-777777777704', N'Sakura Pastel',
         N'{"Exposure":14,"Brightness":5,"Contrast":-18,"Highlights":-20,"Shadows":22,"Temperature":12,"Tint":12,"Saturation":-10,"Clarity":-12,"Texture":-10,"Dehaze":-8}');

    IF (SELECT COUNT(*) FROM @Catalog) <> 15
        THROW 51000, 'Preset catalog must contain exactly 15 rows.', 1;

    IF EXISTS (SELECT 1 FROM @Catalog WHERE ISJSON(AdjustmentValuesJson) <> 1)
        THROW 51001, 'Every preset adjustment map must be valid JSON.', 1;

    IF EXISTS (
        SELECT 1
        FROM @Catalog AS c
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
        THROW 51002, 'Preset adjustment names and values must satisfy BR14 ranges.', 1;

    MERGE dbo.Presets AS target
    USING @Catalog AS source
       ON target.PresetId = source.PresetId
    WHEN MATCHED THEN
        UPDATE SET
            target.Name = source.Name,
            target.IsBuiltIn = 1,
            target.OwnerUserId = NULL,
            target.AdjustmentValuesJson = source.AdjustmentValuesJson
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
        VALUES (source.PresetId, source.Name, 1, NULL, source.AdjustmentValuesJson, SYSDATETIMEOFFSET());

    -- Replacement means obsolete built-ins are removed. The backup table retains
    -- their complete definitions for rollback; custom rows are outside this predicate.
    DELETE p
    FROM dbo.Presets AS p
    WHERE p.IsBuiltIn = 1
      AND NOT EXISTS (SELECT 1 FROM @Catalog AS c WHERE c.PresetId = p.PresetId);

    IF (SELECT COUNT(*) FROM dbo.Presets WHERE IsBuiltIn = 1) <> 15
        THROW 51003, 'Built-in preset replacement did not produce exactly 15 rows.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
