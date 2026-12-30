#ifndef PROCEDURAL_IMAGE_INCLUDED
#define PROCEDURAL_IMAGE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.firsttry.customutils/Shaders/Shared/Common.hlsl"
#include "Packages/com.firsttry.customutils/Shaders/Shared/QuadSDF.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float4 _MainTex_ST;
    float4 _TextureSampleAdd;
CBUFFER_END

// Halftone settings come per element from the style data texture instead of material properties.
#define HALFTONE_EXTERNAL_PARAMS
#include "Packages/com.firsttry.customutils/Shaders/Halftone/HalftoneUtils.hlsl"
#include "Packages/com.firsttry.customutils/Shaders/Theme/GradientUtils.hlsl"

// Written by CustomUtils.Runtime.UI.Theme.StyleData.StyleDataTexture: one row per style, four texels per row.
TEXTURE2D(_ThemeStyleData);

#define NO_STYLE_ROW -1
#define NO_GRADIENT -1.0f
#define STYLE_TEXEL_GRADIENT 0
#define STYLE_TEXEL_HALFTONE 1
#define STYLE_TEXEL_PATTERN 2
#define STYLE_TEXEL_COLOR 3
// Value of CustomUtils.Runtime.UI.Theme.StyleData.StyleDataTexture.PackedRowBase.
#define PACKED_ROW_BASE 256.0f

#define MIN_COVERAGE_WIDTH 1e-4f
#define MIN_ALPHA 1e-4h
#define MIN_CANVAS_DETERMINANT 1e-8f

float4 _ClipRect;
int _UIVertexColorAlwaysGammaSpace;

// Canvas batching rotates normals and tangents with the element, so only the tangent's xy holds a direction
// and everything positional comes through the uv channels.
struct Attributes
{
    float4 positionOS : POSITION;
    float4 color : COLOR;
    float4 tangent : TANGENT;
    float4 uv0 : TEXCOORD0;
    float4 uv1 : TEXCOORD1;
    float4 uv2 : TEXCOORD2;
    float4 uv3 : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// The styles are the same for the whole element, so they are read and prepared once per vertex:
// style texels are 128 bits wide and too slow to read on every pixel of a full-screen image.
struct Varyings
{
    float4 positionHCS : SV_POSITION;
    float4 color : COLOR;
    // Sprite uv (xy), canvas space position (zw).
    float4 uvAndCanvasPosition : TEXCOORD0;
    // Position within the rect (xy), halftone uv of the fill (zw).
    float4 positionAndPatternUV : TEXCOORD1;
    float4 edges : TEXCOORD2;
    // Ring width (x), outline width (y), outline fraction outside the edge (z), tint alpha without the fill style (w).
    float4 effectParams : TEXCOORD3;
    nointerpolation float4 radii : TEXCOORD4;
    // Atlas row coordinate or NO_GRADIENT (x), type (y), direction of a linear gradient, otherwise rotation and
    // diamond direction (zw).
    nointerpolation float4 fillGradient : TEXCOORD5;
    // Fill halftone opacity, 0 without a halftone (x), its blend mode (y), shadow offset in canvas space (zw).
    nointerpolation float4 fillPatternAndShadowOffset : TEXCOORD6;
    nointerpolation half4 outlineColor : TEXCOORD7;
    // Transparent without a shadow.
    nointerpolation half4 shadowColor : TEXCOORD8;
    // Outline style row (x), 1 when the outline has a gradient or halftone (y), the rect's aspect ratio (z).
    nointerpolation float3 outlineStyleAndAspect : TEXCOORD9;
    UNITY_VERTEX_OUTPUT_STEREO
};

// Three base PACKED_ROW_BASE digits, each a row shifted by one. Exact: the packed value stays below 2^24.
float3 UnpackStyleRows(float packedRows)
{
    float remaining = round(packedRows);
    float fillDigit = remaining - floor(remaining / PACKED_ROW_BASE) * PACKED_ROW_BASE;
    remaining = (remaining - fillDigit) / PACKED_ROW_BASE;
    float outlineDigit = remaining - floor(remaining / PACKED_ROW_BASE) * PACKED_ROW_BASE;
    float shadowDigit = (remaining - outlineDigit) / PACKED_ROW_BASE;
    return float3(fillDigit, outlineDigit, shadowDigit) - 1.0f;
}

float4 LoadStyleTexel(int row, int texel)
{
    return LOAD_TEXTURE2D(_ThemeStyleData, int2(texel, row));
}

float4 LoadStyleColor(int row)
{
    return row == NO_STYLE_ROW ? 1.0f : LoadStyleTexel(row, STYLE_TEXEL_COLOR);
}

float4 PrepareFillGradient(float4 gradient)
{
    if (gradient.x < 0.0f)
        return NO_GRADIENT;

    float2 settings = gradient.zw;
    if ((int)round(gradient.y) == GRADIENT_TYPE_LINEAR)
        sincos(DegToRad(gradient.z), settings.y, settings.x);

    return float4(CalculateGradientRowCoordinate(gradient.x), gradient.y, settings);
}

Varyings Vertex(Attributes input)
{
    Varyings output;

    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float2 position = input.uv0.zw;
    // A mirrored element may flip the tangent's sign, which the aspect ratio must not follow.
    float aspectRatio = abs(input.tangent.w);
    float3 styleRows = UnpackStyleRows(input.uv3.w);
    int fillRow = (int)round(styleRows.x);
    int outlineRow = (int)round(styleRows.y);
    int shadowRow = (int)round(styleRows.z);

    output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uvAndCanvasPosition = float4(TRANSFORM_TEX(input.uv0.xy, _MainTex), input.positionOS.xy);
    output.edges = input.uv1;
    output.radii = input.uv2;

    #ifndef UNITY_COLORSPACE_GAMMA
    if (_UIVertexColorAlwaysGammaSpace)
        input.color.rgb = SRGBToLinear(input.color.rgb);
    #endif

    float4 tint = input.color * _Color;
    output.color = tint * LoadStyleColor(fillRow);
    output.effectParams = float4(input.uv3.xyz, tint.a);

    output.fillGradient = NO_GRADIENT;
    float2 patternUV = 0.0f;
    float2 patternSettings = 0.0f;
    if (fillRow != NO_STYLE_ROW)
    {
        output.fillGradient = PrepareFillGradient(LoadStyleTexel(fillRow, STYLE_TEXEL_GRADIENT));

        float4 halftone = LoadStyleTexel(fillRow, STYLE_TEXEL_HALFTONE);
        if (halftone.x >= 0.5f)
        {
            float4 pattern = LoadStyleTexel(fillRow, STYLE_TEXEL_PATTERN);
            patternUV = CalculateHalftoneUV(position, aspectRatio, pattern.xy, pattern.zw, halftone.w);
            patternSettings = halftone.yz;
        }
    }

    output.positionAndPatternUV = float4(position, patternUV);
    output.fillPatternAndShadowOffset = float4(patternSettings, input.tangent.xy);

    output.outlineColor = 0.0h;
    float hasOutlineStyle = 0.0f;
    if (outlineRow != NO_STYLE_ROW)
    {
        output.outlineColor = (half4)LoadStyleTexel(outlineRow, STYLE_TEXEL_COLOR);
        float outlineGradientRow = LoadStyleTexel(outlineRow, STYLE_TEXEL_GRADIENT).x;
        float isOutlineHalftone = LoadStyleTexel(outlineRow, STYLE_TEXEL_HALFTONE).x;
        hasOutlineStyle = outlineGradientRow >= 0.0f || isOutlineHalftone >= 0.5f ? 1.0f : 0.0f;
    }

    output.outlineStyleAndAspect = float3(outlineRow, hasOutlineStyle, aspectRatio);
    output.shadowColor = shadowRow == NO_STYLE_ROW ? 0.0h : (half4)LoadStyleTexel(shadowRow, STYLE_TEXEL_COLOR);
    return output;
}

half4 ApplyFillStyle(half4 color, Varyings input)
{
    float4 gradient = input.fillGradient;
    if (gradient.x >= 0.0f)
    {
        float2 centerPoint = input.positionAndPatternUV.xy - 0.5f;
        int gradientType = (int)round(gradient.y);
        float time = gradientType == GRADIENT_TYPE_LINEAR
            ? dot(centerPoint, gradient.zw) + 0.5f
            : ComputeGradientTime(centerPoint, gradientType, gradient.z, (int)round(gradient.w));
        color *= SAMPLE_TEXTURE2D(_GradientAtlas, sampler_GradientAtlas, float2(time, gradient.x));
    }

    half patternOpacity = input.fillPatternAndShadowOffset.x;
    if (patternOpacity <= 0.0h)
        return color;

    return ApplyHalftonePattern(color, input.positionAndPatternUV.zw, patternOpacity,
        (int)round(input.fillPatternAndShadowOffset.y));
}

// Outlines with a gradient or halftone are rare and thin, so they still read their style per pixel.
half4 ApplyOutlineStyle(half4 color, int row, float2 position, float aspectRatio)
{
    float4 gradient = LoadStyleTexel(row, STYLE_TEXEL_GRADIENT);
    float4 halftone = LoadStyleTexel(row, STYLE_TEXEL_HALFTONE);

    if (gradient.x >= 0.0f)
        color *= SampleThemeGradient(float4(position, gradient.x, gradient.y), float4(gradient.zw, 0.0f, 0.0f));

    if (halftone.x < 0.5f)
        return color;

    float4 pattern = LoadStyleTexel(row, STYLE_TEXEL_PATTERN);
    float2 patternUV = CalculateHalftoneUV(position, aspectRatio, pattern.xy, pattern.zw, halftone.w);
    return ApplyHalftonePattern(color, patternUV, halftone.y, (int)round(halftone.z));
}

// Antialiased coverage of a depth that is positive inside, fading over the depth change of one screen pixel.
float Coverage(float depth, float pixelWidth)
{
    return saturate(depth / pixelWidth + 0.5f);
}

float BandCoverage(float depth, float start, float width, float pixelWidth)
{
    return Coverage(depth - start, pixelWidth) * Coverage(start + width - depth, pixelWidth);
}

float ShapeCoverage(float depth, float ringWidth, float pixelWidth)
{
    return ringWidth > 0.0f ? BandCoverage(depth, 0.0f, ringWidth, pixelWidth) : Coverage(depth, pixelWidth);
}

// How far each edge distance shifts when the shape moves by the shadow offset. The offset arrives transformed
// like the vertices, so it's written in the screen steps of the canvas position, and since edge distances and
// canvas position are both affine across the shape, the shift takes the same steps of the edge distances.
float4 CalculateShadowShift(float2 canvasPosition, float4 edges, float2 shadowOffset)
{
    float2 positionStepX = ddx(canvasPosition);
    float2 positionStepY = ddy(canvasPosition);
    float4 edgeStepX = ddx(edges);
    float4 edgeStepY = ddy(edges);

    float determinant = positionStepX.x * positionStepY.y - positionStepX.y * positionStepY.x;
    // Seen edge-on, the element has no area on screen, so it has no shadow either.
    if (abs(determinant) < MIN_CANVAS_DETERMINANT)
        return 0.0f;

    float stepsX = (shadowOffset.x * positionStepY.y - shadowOffset.y * positionStepY.x) / determinant;
    float stepsY = (positionStepX.x * shadowOffset.y - positionStepX.y * shadowOffset.x) / determinant;
    return stepsX * edgeStepX + stepsY * edgeStepY;
}

half4 BlendOver(half4 top, half4 bottom)
{
    half alpha = top.a + bottom.a * (1.0h - top.a);
    half3 rgb = (top.rgb * top.a + bottom.rgb * bottom.a * (1.0h - top.a)) / max(alpha, MIN_ALPHA);
    return half4(rgb, alpha);
}

float4 Fragment(Varyings input) : SV_Target
{
    int outlineRow = (int)round(input.outlineStyleAndAspect.x);
    float ringWidth = input.effectParams.x;
    float outlineWidth = input.effectParams.y;
    float outlineOutside = input.effectParams.z;

    bool hasOutline = outlineRow != NO_STYLE_ROW;
    float outset = hasOutline ? outlineWidth * outlineOutside : 0.0f;
    float inset = hasOutline ? outlineWidth - outset : 0.0f;

    bool hasShadow = input.shadowColor.a > 0.0h;
    bool hasRoundedCorners = any(input.radii > 0.0f);
    bool isRing = ringWidth > 0.0f;

    // Without corners, ring, outline or shadow the quad is exactly the shape, so the whole quad is covered.
    float edgeCoverage = 1.0f;
    float outlineMask = 0.0f;
    float fillMask = 1.0f;
    float pixelWidth = MIN_COVERAGE_WIDTH;

    // Uniform per element like the shadow branch below, so the screen derivatives inside it stay defined.
    UNITY_BRANCH
    if (hasRoundedCorners || isRing || hasOutline || hasShadow)
    {
        float depth = -SdfMiteredRoundedQuad(input.edges, input.radii);
        pixelWidth = max(fwidth(depth), MIN_COVERAGE_WIDTH);
        // The outer edge (shape plus an outside outline) is antialiased once and the outline replaces the fill
        // inside it, so the fill never bleeds through the outline's antialiased border.
        edgeCoverage = ShapeCoverage(depth + outset, ringWidth, pixelWidth);
        outlineMask = hasOutline ? Coverage(inset - depth, pixelWidth) : 0.0f;
        fillMask = outset > 0.0f ? Coverage(depth, pixelWidth) : 1.0f;
    }

    // The tint alpha carries canvas group fading, so it fades the shadow and the outline too.
    half tintAlpha = input.effectParams.w;

    half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uvAndCanvasPosition.xy);
    half4 fill = (sprite + _TextureSampleAdd) * input.color;
    fill = ApplyFillStyle(fill, input);
    fill.a *= fillMask;

    half4 result = fill;

    if (hasOutline)
    {
        half4 outline = input.outlineColor;

        UNITY_BRANCH
        if (input.outlineStyleAndAspect.y > 0.5f)
            outline = ApplyOutlineStyle(outline, outlineRow, input.positionAndPatternUV.xy,
                input.outlineStyleAndAspect.z);

        outline.a *= outlineMask * tintAlpha;
        result = BlendOver(outline, result);
    }

    result.a *= edgeCoverage;

    // A real branch, so elements without a shadow skip its distance and coverage. The shadow row is the same for
    // every vertex of an element and a pixel quad never spans two triangles, so the branch is uniform per quad
    // and the derivatives inside it stay defined.
    UNITY_BRANCH
    if (hasShadow)
    {
        float2 shadowOffset = input.fillPatternAndShadowOffset.zw;
        float4 shadowShift = CalculateShadowShift(input.uvAndCanvasPosition.zw, input.edges, shadowOffset);

        // The shape hides its own shadow where it's opaque, so only the pixels it doesn't fully cover pay for it.
        // This branch differs between pixels, so it takes no derivatives: the shadow is the shape moved, so its depth
        // changes across the screen at the shape's rate and the shape's pixel width antialiases it.
        UNITY_BRANCH
        if (result.a < 1.0h)
        {
            float shadowDepth = -SdfMiteredRoundedQuad(input.edges - shadowShift, input.radii);
            float shadowCoverage = ShapeCoverage(shadowDepth + outset, ringWidth, pixelWidth);

            half4 shadow = input.shadowColor;
            shadow.a *= shadowCoverage * tintAlpha;
            result = BlendOver(result, shadow);
        }
    }

    #ifdef UNITY_UI_CLIP_RECT
    result.a *= UnityGet2DClipping(input.uvAndCanvasPosition.zw, _ClipRect);
    #endif

    clip(result.a - 0.001f);

    return result;
}

#endif
