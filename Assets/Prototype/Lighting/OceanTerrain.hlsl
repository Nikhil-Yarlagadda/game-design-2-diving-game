#ifndef OCEAN_TERRAIN_INCLUDED
#define OCEAN_TERRAIN_INCLUDED

TEXTURE2D(_SandTexture);
SAMPLER(sampler_SandTexture);
TEXTURE2D(_RockTexture);
SAMPLER(sampler_RockTexture);
TEXTURE2D(_KelpTexture);
SAMPLER(sampler_KelpTexture);
TEXTURE2D(_ChasmTexture);
SAMPLER(sampler_ChasmTexture);

// Convert world distances to atlas offsets so the bevel width stays stable across the map.
float2 TerrainAtlasOffset(float2 offset)
{
    return float2(dot(_WorldToSpriteU.xy, offset), dot(_WorldToSpriteV.xy, offset));
}

// Sample only the assigned sprite's slice, even when the atlas has nearby shapes.
half2 TerrainMaskAndFeather(float2 uv)
{
    float2 inset = _MainTex_TexelSize.xy * 0.5;
    half inside = all(uv >= _SpriteUVRect.xy) && all(uv <= _SpriteUVRect.zw) ? 1.0 : 0.0;
    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, clamp(uv, _SpriteUVRect.xy + inset, _SpriteUVRect.zw - inset)).ag * inside;
}

// Read just the collider-derived silhouette for solid terrain and the chasm.
half TerrainMask(float2 uv)
{
    return TerrainMaskAndFeather(uv).x;
}

// Test the projected opening at a depth here. The rear wall spans more of the opening.
half ChasmOpening(float2 uv, float depth)
{
    half opening = TerrainMask(uv + TerrainAtlasOffset(float2(0.0, -3.0 * depth)));
    opening = min(opening, TerrainMask(uv + TerrainAtlasOffset(float2(0.0, 0.40 * depth))));
    opening = min(opening, TerrainMask(uv + TerrainAtlasOffset(float2(0.72 * depth, 0.0))));
    return min(opening, TerrainMask(uv - TerrainAtlasOffset(float2(0.72 * depth, 0.0))));
}

// Shade the authored surfaces while retaining the collider-derived footprint.
half4 SampleOceanTerrain(float2 uv, float2 world)
{
    if (_TerrainSurface < 1.5)
    {
        half3 sand = SAMPLE_TEXTURE2D(_SandTexture, sampler_SandTexture, world / 17.0).rgb;
        return half4(sand * half3(0.38, 0.62, 0.72), 1.0);
    }

    half2 mask = TerrainMaskAndFeather(uv);
    half cover = mask.x;
    if (_TerrainSurface > 4.5)
    {
        float2 floorUV = float2(dot(world, float2(0.92, -0.39)), dot(world, float2(0.39, 0.92))) / 17.0;
        half3 floor = SAMPLE_TEXTURE2D(_ChasmTexture, sampler_ChasmTexture, floorUV + float2(0.47, 0.19)).rgb;
        half openWater = ChasmOpening(uv, 1.6);
        return half4(floor * lerp(0.26, 0.55, openWater), cover);
    }

    if (_TerrainSurface > 2.5 && _TerrainSurface < 3.5)
    {
        float2 fromSwimmer = world - _FlashlightOrigin.xy;
        float distanceToSwimmer = length(fromSwimmer);
        float influence = _KelpFlow.w * (1.0 - smoothstep(0.2, 1.65, distanceToSwimmer));
        float2 push = fromSwimmer / max(distanceToSwimmer, 0.35);
        float2 bend = (push * 0.45 + _KelpFlow.xy * 0.43) * influence;
        float patchHeight = max(_SpriteUVRect.w - _SpriteUVRect.y, 0.00001);
        float y = (uv.y - _SpriteUVRect.y - TerrainAtlasOffset(bend).y) / patchHeight;
        float sway = 0.11 * sin(world.y * 1.25 + world.x * 0.12 + _OceanTime * 0.95);
        half4 kelp = SAMPLE_TEXTURE2D(_KelpTexture, sampler_KelpTexture,
            float2((world.x + sway - bend.x) / 7.5, saturate(y)));
        half feather = smoothstep(0.015, 1.0, mask.y);
        return half4(kelp.rgb * half3(0.85, 1.27, 1.23), cover * feather * kelp.a);
    }

    half3 stone = SAMPLE_TEXTURE2D(_RockTexture, sampler_RockTexture, world / 8.0).rgb;
    half3 strata = SAMPLE_TEXTURE2D(_RockTexture, sampler_RockTexture, (world + float2(2.3, 4.6)) / 5.3).rgb;
    if (_TerrainSurface > 3.5)
    {
        half opening = ChasmOpening(uv, 1.0);
        half lip = 1.0 - ChasmOpening(uv, 0.13);
        half shelf = ChasmOpening(uv, 0.35);
        half lowerWall = ChasmOpening(uv, 0.69);
        half3 wall = lerp(stone * half3(0.65, 0.75, 0.88), strata * half3(0.29, 0.42, 0.56), shelf);
        wall = lerp(wall, strata * half3(0.09, 0.16, 0.24), lowerWall);
        wall = lerp(wall, stone * half3(1.1, 1.19, 1.25), lip);
        return half4(wall, cover * (1.0 - opening));
    }

    // Shade ledges inside the collider-derived mask. The outer edge uses only the baked alpha.
    half upperFace = TerrainMask(uv + TerrainAtlasOffset(float2(0.32, 0.73)));
    half middleFace = TerrainMask(uv + TerrainAtlasOffset(float2(0.11, 0.30)));
    half3 baseStone = strata * half3(0.54, 0.63, 0.75);
    half3 shelf = lerp(baseStone, strata * half3(0.76, 0.88, 1.0), middleFace);
    return half4(lerp(shelf, stone * half3(1.03, 1.15, 1.22), upperFace), cover);
}
#endif
