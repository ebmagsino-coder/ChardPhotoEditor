-- ChardPhotoEditor Seed Data: Built-in Presets
-- Version: 002
-- Description: Seeds the curated built-in presets (PRESET-1 / BR6.1).

USE ChardPhotoEditor;
GO

-- Only insert if no built-in presets exist yet (idempotent)
IF NOT EXISTS (SELECT 1 FROM Presets WHERE IsBuiltIn = 1)
BEGIN
    -- "Vivid" - boosts saturation and contrast
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '11111111-1111-1111-1111-111111111111',
        'Vivid',
        1,
        NULL,
        '{"Saturation":40,"Contrast":20}',
        SYSDATETIMEOFFSET()
    );

    -- "B&W" - desaturates completely
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '22222222-2222-2222-2222-222222222222',
        'B&W',
        1,
        NULL,
        '{"Saturation":-100}',
        SYSDATETIMEOFFSET()
    );

    -- "Vintage" - warm tone, slight desaturation, lower contrast
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '33333333-3333-3333-3333-333333333333',
        'Vintage',
        1,
        NULL,
        '{"Temperature":30,"Saturation":-20,"Contrast":-15,"Brightness":5}',
        SYSDATETIMEOFFSET()
    );

    -- "Cool" - cool/blue tone shift
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '44444444-4444-4444-4444-444444444444',
        'Cool',
        1,
        NULL,
        '{"Temperature":-40,"Tint":-10}',
        SYSDATETIMEOFFSET()
    );

    -- "Bright & Airy" - increased exposure and brightness, slight desaturation
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '55555555-5555-5555-5555-555555555555',
        'Bright & Airy',
        1,
        NULL,
        '{"Exposure":25,"Brightness":20,"Saturation":-10,"Shadows":30}',
        SYSDATETIMEOFFSET()
    );
END
GO
