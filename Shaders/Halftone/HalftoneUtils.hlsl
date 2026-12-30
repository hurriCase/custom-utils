#ifndef HALFTONE_OVERLAY_INCLUDED
#define HALFTONE_OVERLAY_INCLUDED

TEXTURE2D(_HalftoneTex);
SAMPLER(sampler_HalftoneTex);

// Values of CustomUtils.Runtime.UI.Halftone.HalftoneBlendMode.
#define HALFTONE_BLEND_NORMAL 0
#define HALFTONE_BLEND_MULTIPLY 2
#define HALFTONE_BLEND_COLOR_BURN 3
#define HALFTONE_BLEND_COLOR_DODGE 7
#define HALFTONE_BLEND_LINEAR_DODGE 8
#define HALFTONE_BLEND_OVERLAY 9
#define HALFTONE_BLEND_COLOR_BURN_BLACK 10
#define HALFTONE_BLEND_COLOR_BURN_BLACK_INVERTED 11

static const float HalftoneEpsilon = 1e-4;
// Half precision and sRGB round trips land near, not exactly on, 0 and 1; within half an 8-bit step counts as equal.
static const float HalftoneChannelTolerance = 0.5 / 255.0;
static const float HalftoneMidGray = 0.5;
// Brightest channel of the dark gray dots in T_Halftone.
static const float HalftoneDotGray = 35.0 / 255.0;
static const float2 HalftoneUVCenter = float2(0.5, 0.5);

// Blend formulas follow the W3C Compositing spec, which Figma implements.
half3 HalftoneBlendMultiply(half3 baseColor, half3 patternColor)
{
    return baseColor * patternColor;
}

half3 HalftoneBlendScreen(half3 baseColor, half3 patternColor)
{
    return baseColor + patternColor - baseColor * patternColor;
}

half3 HalftoneBlendHardLight(half3 baseColor, half3 patternColor)
{
    half3 isLighterThanMidGray = step(HalftoneMidGray, patternColor);
    half3 multiplied = HalftoneBlendMultiply(baseColor, 2.0 * patternColor);
    half3 screened = HalftoneBlendScreen(baseColor, 2.0 * patternColor - 1.0);
    return lerp(multiplied, screened, isLighterThanMidGray);
}

half3 HalftoneBlendColorBurn(half3 baseColor, half3 patternColor)
{
    half3 result = 1.0 - min(1.0, (1.0 - baseColor) / max(patternColor, HalftoneEpsilon));
    result = lerp(result, 0.0, step(patternColor, HalftoneChannelTolerance));
    return lerp(result, 1.0, step(1.0 - HalftoneChannelTolerance, baseColor));
}

half3 HalftoneBlendColorDodge(half3 baseColor, half3 patternColor)
{
    half3 result = min(1.0, baseColor / max(1.0 - patternColor, HalftoneEpsilon));
    return lerp(result, 0.0, step(baseColor, HalftoneChannelTolerance));
}

half3 HalftoneDarkenDotsToBlack(half3 patternColor)
{
    return saturate((patternColor - HalftoneDotGray) / (1.0 - HalftoneDotGray));
}

half3 HalftoneBlend(half3 baseColor, half3 patternColor, int blendMode)
{
    switch (blendMode)
    {
        case HALFTONE_BLEND_MULTIPLY:
            return HalftoneBlendMultiply(baseColor, patternColor);
        case HALFTONE_BLEND_COLOR_BURN:
            return HalftoneBlendColorBurn(baseColor, patternColor);
        case HALFTONE_BLEND_COLOR_BURN_BLACK:
            return HalftoneBlendColorBurn(baseColor, HalftoneDarkenDotsToBlack(patternColor));
        case HALFTONE_BLEND_COLOR_BURN_BLACK_INVERTED:
            return HalftoneBlendColorBurn(baseColor, 1.0 - HalftoneDarkenDotsToBlack(patternColor));
        case HALFTONE_BLEND_COLOR_DODGE:
            return HalftoneBlendColorDodge(baseColor, patternColor);
        // Overlay is Hard Light with the two colors swapped.
        case HALFTONE_BLEND_OVERLAY:
            return HalftoneBlendHardLight(patternColor, baseColor);
        default:
            return patternColor;
    }
}

// Figma's Plus lighter is a compositing operator, not a blend mode: the pattern is added scaled by its alpha
// instead of the blended result being faded in by alpha.
half3 HalftoneComposite(half3 baseColor, half3 patternColor, half patternAlpha, int blendMode)
{
    if (blendMode == HALFTONE_BLEND_LINEAR_DODGE)
        return min(baseColor + patternColor * patternAlpha, 1.0);

    half3 blendedColor = saturate(HalftoneBlend(baseColor, patternColor, blendMode));
    return lerp(baseColor, blendedColor, patternAlpha);
}

// Figma blends in sRGB, so in a Linear project the math runs in gamma space. The fast conversions are close
// approximations of the exact sRGB curve, which costs a pow per channel on every pixel.
half3 HalftoneToBlendSpace(half3 color)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return saturate(color);
    #else
    return saturate(FastLinearToSRGB(color));
    #endif
}

half3 HalftoneFromBlendSpace(half3 color)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return color;
    #else
    return FastSRGBToLinear(color);
    #endif
}

// Affine in the element's position, so graphics with a quad mesh can compute it per vertex.
float2 CalculateHalftoneUV(
    float2 uv,
    float aspectRatio,
    float2 patternOffset,
    float2 patternScale,
    float patternRotation)
{
    float2 rotatedUV = uv;

    // Uniform per element, so the pattern sample keeps defined derivatives.
    UNITY_BRANCH
    if (patternRotation != 0.0)
    {
        // Rotation happens in pixel proportions; in raw UVs a non-square element would shear the pattern.
        float2 aspectScale = float2(aspectRatio, 1.0);
        float2 centeredUV = (uv - HalftoneUVCenter) * aspectScale;
        float rotationSin, rotationCos;
        // Negated: rotating the UVs by +angle turns the pattern clockwise, but positive should be counter-clockwise.
        float rotationRadians = DegToRad(-patternRotation);
        sincos(rotationRadians, rotationSin, rotationCos);
        rotatedUV = float2(
            rotationCos * centeredUV.x - rotationSin * centeredUV.y,
            rotationSin * centeredUV.x + rotationCos * centeredUV.y
        ) / aspectScale + HalftoneUVCenter;
    }

    return rotatedUV * patternScale + patternOffset;
}

half4 ApplyHalftonePattern(half4 baseColor, float2 patternUV, half patternOpacity, int blendMode)
{
    float2 withinBounds = step(0.0, patternUV) * step(patternUV, 1.0);
    half insidePattern = withinBounds.x * withinBounds.y;

    half4 pattern = SAMPLE_TEXTURE2D(_HalftoneTex, sampler_HalftoneTex, patternUV);

    half patternAlpha = pattern.a * insidePattern * patternOpacity;

    // Where the pattern adds nothing (outside its bounds, transparent texels, zero opacity) the blend leaves the base
    // color unchanged, so the color space round trips and the blend are skipped there.
    if (patternAlpha <= 0.0)
        return baseColor;

    half3 baseColorBlend = HalftoneToBlendSpace(baseColor.rgb);
    half3 patternColorBlend = HalftoneToBlendSpace(pattern.rgb);
    half3 finalColor = HalftoneComposite(baseColorBlend, patternColorBlend, patternAlpha, blendMode);

    return half4(HalftoneFromBlendSpace(finalColor), baseColor.a);
}

// Graphics with their own halftone material read the settings from material properties.
#ifndef HALFTONE_EXTERNAL_PARAMS
half4 ApplyHalftone(half4 baseColor, float2 uv)
{
    float2 patternUV = CalculateHalftoneUV(uv, _AspectRatio, _PatternOffset.xy, _PatternScale.xy, _PatternRotation);
    return ApplyHalftonePattern(baseColor, patternUV, _PatternOpacity, (int)_BlendMode);
}
#endif

#endif