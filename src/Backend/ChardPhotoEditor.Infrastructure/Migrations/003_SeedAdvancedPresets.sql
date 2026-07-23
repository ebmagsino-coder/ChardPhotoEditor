-- ChardPhotoEditor Seed Data: Advanced Presets (Scope Expansion)
-- Version: 003
-- Description: Seeds additional built-in presets per user's approved scope expansion:
-- multiple Japan-themed presets, Matte, and cinematic/dramatic-themed presets (BR14).

USE ChardPhotoEditor;
GO

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Tokyo Nights')
BEGIN
    -- "Tokyo Nights" - vivid neon, high contrast, cool shadows (cyberpunk aesthetic)
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666601',
        'Tokyo Nights',
        1, NULL,
        '{"Contrast":35,"Saturation":30,"Temperature":-20,"Shadows":-20,"Clarity":25,"Dehaze":15}',
        SYSDATETIMEOFFSET()
    );
END

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Kyoto Serenity')
BEGIN
    -- "Kyoto Serenity" - muted, pastel, soft minimalist look
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666602',
        'Kyoto Serenity',
        1, NULL,
        '{"Saturation":-25,"Contrast":-10,"Temperature":-10,"Highlights":-15,"Clarity":-10}',
        SYSDATETIMEOFFSET()
    );
END

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Sakura')
BEGIN
    -- "Sakura" - warm pink tint, soft contrast, spring/cherry-blossom aesthetic
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666603',
        'Sakura',
        1, NULL,
        '{"Temperature":15,"Tint":10,"Contrast":-15,"Brightness":10,"Saturation":-5}',
        SYSDATETIMEOFFSET()
    );
END

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Matte')
BEGIN
    -- "Matte" - lifted blacks (faded shadows), lower contrast, desaturated
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666604',
        'Matte',
        1, NULL,
        '{"Contrast":-30,"Shadows":25,"Saturation":-15,"Dehaze":-20,"Texture":-10}',
        SYSDATETIMEOFFSET()
    );
END

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Cinematic')
BEGIN
    -- "Cinematic" - teal/orange split-tone approximation via temperature+tint, deep shadows, film grain
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666605',
        'Cinematic',
        1, NULL,
        '{"Contrast":25,"Shadows":-25,"Highlights":-10,"Temperature":-10,"Tint":5,"FilmGrain":15,"Clarity":10}',
        SYSDATETIMEOFFSET()
    );
END

IF NOT EXISTS (SELECT 1 FROM Presets WHERE Name = 'Dramatic Noir')
BEGIN
    -- "Dramatic Noir" - high-contrast black & white with deep shadows and grain
    INSERT INTO Presets (PresetId, Name, IsBuiltIn, OwnerUserId, AdjustmentValuesJson, CreatedAt)
    VALUES (
        '66666666-6666-6666-6666-666666666606',
        'Dramatic Noir',
        1, NULL,
        '{"Saturation":-100,"Contrast":45,"Shadows":-35,"Highlights":-15,"FilmGrain":25,"Vignette":30}',
        SYSDATETIMEOFFSET()
    );
END
GO
