# Preset Research and Replacement Catalog

## Research Method

This catalog uses public photography/editing guidance to identify useful visual principles and category coverage, then translates those principles into original ChardPhotoEditor values. It does not copy Adobe, commercial, or community preset files, LUTs, XMP files, names, or protected parameter definitions.

Content was rephrased for compliance with licensing restrictions.

## Sources and Applied Principles

| Source | Owner / date | Rephrased principle | ChardPhotoEditor application |
|---|---|---|---|
| [Apply presets in Lightroom on the web](https://helpx.adobe.com/lightroom/web/edit-photos/use-presets/apply-presets.html) | Adobe, accessed 2026-07-31 | A useful catalog spans intensity and purpose categories such as subtle/strong, monochrome, cool/warm, bright/dark, cinematic, film-inspired, portrait, landscape, travel, and seasonal looks. Preset strength should remain adjustable. | The replacement catalog deliberately covers those broad jobs while preserving the existing non-destructive 0-100 Amount model. |
| [Apply presets to photos](https://learn.adobe.com/lightroom/mobile/work-with-presets/apply-presets.html) | Adobe, updated 2026-06-05 | Presets combine exposure, color, contrast, and tone into repeatable looks, and users should be able to vary effect intensity. | Each preset uses a selective combination of controls rather than setting every slider; intensity remains independent from manual edits. |
| [Adjust effects in Lightroom](https://helpx.adobe.com/au/lightroom/mobile/adjust-light-and-color/adjust-effects-in-lightroom-for-mobile.html) | Adobe, updated 2026-06-09 | Texture affects fine detail, clarity changes local edge contrast, positive dehaze reveals detail, negative dehaze adds atmosphere, grain suggests analog character, and vignette can guide attention. Excessive clarity can create halos. | Clarity/texture/dehaze are kept moderate. Grain is reserved for film/cinematic looks. Vignette is used mainly for centered, cinematic, portrait, and noir looks. |
| [Vignette in photography](https://www.adobe.com/uk/creativecloud/photography/discover/what-is-vignette-in-photography.html) | Adobe, accessed 2026-07-31 | A subtle vignette can guide attention to a central subject and support vintage styling, but it is often unsuitable for broad landscapes or multi-subject scenes. | Portrait, film, cinematic, neon, and noir presets use controlled positive vignette; landscape presets avoid it. |
| [Adjust colors in Lightroom](https://learn.adobe.com/lightroom/mobile/adjust-light-and-color/adjust-colors.html) | Adobe, updated 2026-06-05 | Temperature and tint are white-balance controls, while exposure and contrast are global tone controls; neutral correction should be separated from creative color shifts. | Natural presets use small temperature/tint values. Creative presets use stronger but bounded shifts and do not claim selective split-toning unsupported by this app. |
| [Neon light photography guide](https://www.adobe.com/au/creativecloud/photography/discover/neon-light-photography.html) | Adobe, accessed 2026-07-31 | Neon night photography depends on protecting bright colored signs while retaining the darker environment and deliberate color intensity. | Tokyo Neon lowers exposure, protects highlights, deepens shadows, adds cool-magenta color, and uses moderate saturation/dehaze rather than indiscriminate maximum saturation. |
| [Cherry blossom varieties in Japan](https://www.japan.travel/en/sg/story/japan-cherry-blossom-season-types/) | Japan National Tourism Organization, 2023-03-01 | Common Somei Yoshino blossoms move from pale pink toward white, suggesting a light, delicate rather than heavily saturated treatment. | Sakura Pastel uses lifted exposure/shadows, reduced contrast/saturation, and a restrained warm-magenta bias. |
| [Meguro River cherry blossoms](https://www.japan.travel/en/spot/377/) | Japan National Tourism Organization, accessed 2026-07-31 | Sakura scenes are characterized by white and pink spring tones. | Sakura Pastel preserves highlights and avoids strong contrast that would crush pale petals. |

## Translation Constraints

- Values use only the 15 supported adjustment types.
- Every value is within its domain range; `PortraitBlur` is excluded from all built-ins because it is subject-dependent.
- Positive `Vignette` darkens edges in this application; negative values lighten edges.
- Positive `Tint` adds magenta and negative `Tint` adds green.
- Positive `Temperature` warms and negative `Temperature` cools.
- Presets omit irrelevant controls so manual settings for omitted adjustments remain untouched by BR15 blending.
- Full desaturation is used only for intentional monochrome looks.
- Because the app lacks curves, HSL, selective masks, and split toning, names and descriptions avoid claiming exact film-stock or proprietary cinematic emulation.

## Replacement Catalog

### 1. Clean Pop

- **Category**: Natural / everyday
- **Best for**: General daylight, travel, family, and quick enhancement
- **Intent**: Modest contrast and color with recovered highlights/shadows; avoids a visibly filtered result.
- **Values**: `Exposure 6`, `Contrast 10`, `Saturation 8`, `Highlights -8`, `Shadows 10`, `Clarity 6`

### 2. Bright and Airy

- **Category**: Lifestyle / bright
- **Best for**: Interiors, food, lifestyle, and soft daylight portraits
- **Intent**: Lift overall light and shadows while restraining contrast and color.
- **Values**: `Exposure 18`, `Brightness 10`, `Contrast -12`, `Highlights -18`, `Shadows 28`, `Saturation -6`, `Temperature 6`, `Clarity -5`

### 3. Soft Portrait

- **Category**: Portrait
- **Best for**: Single-subject portraits and flattering skin presentation
- **Intent**: Protect highlights, open shadows, warm slightly, and reduce microcontrast without background blur.
- **Values**: `Exposure 8`, `Contrast -8`, `Highlights -20`, `Shadows 18`, `Temperature 8`, `Tint 4`, `Saturation -5`, `Texture -15`, `Clarity -8`, `Vignette 8`

### 4. Golden Hour

- **Category**: Warm / seasonal
- **Best for**: Sunset, backlit portraits, travel, and autumn scenes
- **Intent**: Warm the image while preserving bright skies and adding controlled depth.
- **Values**: `Exposure 5`, `Contrast 10`, `Highlights -18`, `Shadows 8`, `Temperature 28`, `Tint 5`, `Saturation 12`, `Dehaze 6`

### 5. Alpine Crisp

- **Category**: Landscape
- **Best for**: Mountains, outdoor vistas, architecture, and clear skies
- **Intent**: Recover highlight and shadow detail, add atmospheric separation, and strengthen texture without vignette.
- **Values**: `Exposure 4`, `Contrast 18`, `Highlights -25`, `Shadows 20`, `Saturation 14`, `Temperature -4`, `Dehaze 18`, `Clarity 16`, `Texture 10`

### 6. Coastal Cool

- **Category**: Cool / landscape
- **Best for**: Sea, overcast travel, modern architecture, and blue-hour scenes
- **Intent**: Create a clean cool bias with restrained saturation and open tonal detail.
- **Values**: `Exposure 8`, `Contrast 8`, `Highlights -20`, `Shadows 16`, `Temperature -18`, `Tint -3`, `Saturation -4`, `Dehaze 8`, `Clarity 8`

### 7. Cinematic Teal

- **Category**: Cinematic
- **Best for**: Urban scenes, vehicles, environmental portraits, and dramatic travel
- **Intent**: A cool green-leaning global grade with deep tones, protected highlights, subtle grain, and edge focus. It is an original approximation, not split toning.
- **Values**: `Contrast 24`, `Highlights -22`, `Shadows -24`, `Temperature -14`, `Tint -4`, `Saturation -6`, `Clarity 10`, `Dehaze 8`, `Vignette 20`, `FilmGrain 8`

### 8. Moody Ember

- **Category**: Cinematic / warm dark
- **Best for**: Night interiors, concerts, autumn, and low-key portraits
- **Intent**: Deep, warm mood with controlled color and protected bright areas.
- **Values**: `Exposure -6`, `Contrast 28`, `Highlights -28`, `Shadows -18`, `Temperature 18`, `Tint 6`, `Saturation -8`, `Dehaze 12`, `Vignette 24`, `FilmGrain 10`

### 9. Analog Fade

- **Category**: Film-inspired / matte
- **Best for**: Street, travel diaries, lifestyle, and nostalgic scenes
- **Intent**: Lift dark tones, lower contrast and saturation, soften detail, and add moderate grain.
- **Values**: `Contrast -22`, `Highlights -12`, `Shadows 26`, `Saturation -18`, `Temperature 10`, `Tint 4`, `Dehaze -14`, `Clarity -8`, `Texture -10`, `FilmGrain 18`, `Vignette 10`

### 10. Vintage Grain

- **Category**: Film-inspired / vintage
- **Best for**: Street, old architecture, markets, and casual portraits
- **Intent**: Warm, restrained color with visible grain and classic edge darkening.
- **Values**: `Contrast 6`, `Highlights -14`, `Shadows 14`, `Saturation -22`, `Temperature 20`, `Tint 5`, `Dehaze -6`, `FilmGrain 28`, `Vignette 16`, `Clarity -4`

### 11. Classic Monochrome

- **Category**: Black and white
- **Best for**: Documentary, architecture, portraits, and texture studies
- **Intent**: Balanced monochrome with moderate contrast and detail rather than crushed blacks.
- **Values**: `Saturation -100`, `Contrast 20`, `Highlights -18`, `Shadows 12`, `Clarity 12`, `Texture 8`, `FilmGrain 10`

### 12. Noir Contrast

- **Category**: Black and white / dramatic
- **Best for**: Strong directional light, night streets, silhouettes, and dramatic portraits
- **Intent**: Deliberately hard monochrome with deep shadows, strong edge detail, grain, and vignette.
- **Values**: `Saturation -100`, `Exposure -4`, `Contrast 42`, `Highlights -30`, `Shadows -28`, `Clarity 22`, `Sharpening 15`, `FilmGrain 22`, `Vignette 32`

### 13. Tokyo Neon

- **Category**: Japan-inspired / urban night
- **Best for**: Neon streets, signs, wet pavement, nightlife, and futuristic architecture
- **Intent**: Protect luminous signs, retain a dark environment, and emphasize cool-magenta city color without clipping saturation.
- **Values**: `Exposure -4`, `Contrast 30`, `Highlights -24`, `Shadows -18`, `Temperature -18`, `Tint 10`, `Saturation 22`, `Dehaze 16`, `Clarity 18`, `Vignette 18`

### 14. Kyoto Quiet

- **Category**: Japan-inspired / muted travel
- **Best for**: Temples, gardens, wood architecture, mist, and contemplative scenes
- **Intent**: Soft, low-saturation tonality with open shadows and atmospheric calm.
- **Values**: `Exposure 8`, `Contrast -14`, `Highlights -24`, `Shadows 24`, `Temperature 5`, `Tint -3`, `Saturation -20`, `Clarity -10`, `Texture -8`, `Dehaze -6`

### 15. Sakura Pastel

- **Category**: Japan-inspired / spring
- **Best for**: Cherry blossoms, spring portraits, flowers, and pale scenes
- **Intent**: Preserve delicate white/pink highlights with lifted exposure, open shadows, soft detail, and restrained warmth/magenta.
- **Values**: `Exposure 14`, `Brightness 5`, `Contrast -18`, `Highlights -20`, `Shadows 22`, `Temperature 12`, `Tint 12`, `Saturation -10`, `Clarity -12`, `Texture -10`, `Dehaze -8`

## Catalog Coverage

| Coverage area | Presets |
|---|---|
| Natural / quick enhancement | Clean Pop, Bright and Airy |
| Portrait / warm | Soft Portrait, Golden Hour |
| Landscape / cool | Alpine Crisp, Coastal Cool |
| Cinematic | Cinematic Teal, Moody Ember |
| Film-inspired | Analog Fade, Vintage Grain |
| Monochrome | Classic Monochrome, Noir Contrast |
| Japan-inspired | Tokyo Neon, Kyoto Quiet, Sakura Pastel |

## Quality Guardrails

- **Subtle defaults**: Most values remain within +/-30 so 100% intensity is usable and 50% remains meaningful.
- **Highlight safety**: Bright, portrait, landscape, neon, and blossom looks lower highlights rather than increasing them.
- **Detail discipline**: Clarity and texture stay below halo-prone extremes; soft looks use negative values intentionally.
- **Contextual vignette**: Broad landscapes avoid vignette; centered or dramatic looks use it deliberately.
- **Determinism**: Film grain must use a stable seed in browser and server implementations.
- **Non-destructive behavior**: Catalog values are render-time targets only; manual sliders remain unchanged at all intensity levels.
- **Honest naming**: No preset claims an exact commercial film stock or a selective color-grade capability the application does not provide.
