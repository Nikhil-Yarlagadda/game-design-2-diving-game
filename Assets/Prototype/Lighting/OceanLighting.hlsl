#ifndef OCEAN_LIGHTING_INCLUDED
#define OCEAN_LIGHTING_INCLUDED
// Keep in sync with FlashlightController.MaxEdges.
#define OCEAN_MAX_EDGES 1024
CBUFFER_START(UnityPerMaterial)
    half4 _Color;
    float4 _FlashlightOrigin, _FlashlightDirection;
    float _AmbientBrightness, _ConeAngle, _CoreAngle, _SpillAngle, _SpillInnerAngle;
    float _HalfStrengthDistance, _BeamFadeStart, _BeamRange, _BeamIntensity;
    float _SpillIntensity, _SpillFadeStart, _SpillRange;
    float _PlayerLightRadius, _HaloFeather, _PlayerHaloStrength;
    float _SelfBlocker, _Reveal, _EnableExternalAlpha;
    float _SceneryEffects, _ObstacleEffects, _RequireBeam;
    float _TerrainSurface;
    float4 _KelpFlow;
    float4 _SpriteUVRect, _WorldToSpriteU, _WorldToSpriteV;
    float _WaterStrength, _RefractionTexels, _WaterSpeed, _OceanTime, _BubbleStyle;
    int _BlockerCount;
    float4 _BlockerRowsX[32], _BlockerRowsY[32];
    int _EdgeCount;
#if !defined(SHADER_API_GLES3)
    float4 _PolygonEdges[OCEAN_MAX_EDGES];
    float _EdgeOwners[OCEAN_MAX_EDGES];
#endif
#if defined(OCEAN_WATER_OVERLAY)
    float _RippleIntensity, _GlowSharpness, _GlowCutoff;
    float _LeftCellSize, _RightCellSize, _CellJitter, _RightRotation;
    float _LeftWebIntensity, _RightWebIntensity;
    float _LeftDriftSpeed, _RightDriftSpeed, _WobbleAmplitude, _WobbleFrequency, _WobbleSpeed;
#endif
CBUFFER_END
#if defined(SHADER_API_GLES3)
// Keep polygon data outside the uniform block on WebGL 2.
TEXTURE2D_FLOAT(_PolygonEdgeTexture);
#endif

// Exponential shoulders have no visible outer circle or straight cone seam.
float OceanCircle(float distance)
{
    float shoulder = max(0.0, distance - _PlayerLightRadius) / max(0.001, _HaloFeather);
    return _PlayerLightRadius > 0.0 ? saturate(_PlayerHaloStrength) * exp2(-2.0 * pow(shoulder, 1.5))
        * (1.0 - smoothstep(3.0, 4.0, shoulder)) : 0.0;
}

float OceanAngularMask(float cosine, float innerAngle, float outerAngle)
{
    float angle = degrees(acos(clamp(cosine, -1.0, 1.0)));
    float outer = outerAngle * 0.5;
    float shoulder = angle / max(0.5, innerAngle * 0.5);
    return exp2(-shoulder * shoulder) * (1.0 - smoothstep(outer * 0.65, outer, angle));
}

float OceanForwardLight(float2 displacement)
{
    float distance = length(displacement);
    float cosine = distance > 0.00001 ? dot(displacement / distance, _FlashlightDirection.xy) : 1.0;
    float beam = _BeamIntensity * OceanAngularMask(cosine, _CoreAngle, _ConeAngle)
        * exp2(-distance / max(0.001, _HalfStrengthDistance))
        * (1.0 - smoothstep(_BeamFadeStart, max(_BeamFadeStart + 0.001, _BeamRange), distance));
    float spill = _SpillIntensity * OceanAngularMask(cosine, _SpillInnerAngle, _SpillAngle)
        * exp2(-distance / max(0.001, _HalfStrengthDistance * 2.0))
        * (1.0 - smoothstep(_SpillFadeStart, max(_SpillFadeStart + 0.001, _SpillRange), distance));
    return 1.0 - (1.0 - saturate(beam)) * (1.0 - saturate(spill));
}

bool OceanSlab(float start, float step, inout float enter, inout float exit)
{
    if (abs(step) < 0.000001) return abs(start) <= 1.0;
    float a = (-1.0 - start) / step, b = (1.0 - start) / step;
    enter = max(enter, min(a, b));
    exit = min(exit, max(a, b));
    return enter <= exit;
}

// A ray that intersects a solid blocker cannot transmit forward light.
float OceanTransmission(float2 endpoint)
{
    float2 ray = endpoint - _FlashlightOrigin.xy;
    [loop] for (int i = 0; i < min(_BlockerCount, 32); i++)
    {
        float4 rowX = _BlockerRowsX[i], rowY = _BlockerRowsY[i];
        if (rowX.w == 0.0 || i == (int)_SelfBlocker) continue;
        float3 origin = float3(_FlashlightOrigin.xy, 1.0);
        float2 start = float2(dot(rowX.xyz, origin), dot(rowY.xyz, origin));
        float2 step = float2(dot(rowX.xy, ray), dot(rowY.xy, ray));
        float enter = 0.0, exit = 1.0;
        if (OceanSlab(start.x, step.x, enter, exit) && OceanSlab(start.y, step.y, enter, exit)
            && exit > 0.00001 && enter < 1.0) return 0.0;
    }
    [loop] for (int e = 0; e < min(_EdgeCount, OCEAN_MAX_EDGES); e++)
    {
#if defined(SHADER_API_GLES3)
        float owner = LOAD_TEXTURE2D(_PolygonEdgeTexture, int2(e, 1)).x;
        if ((int)owner == (int)_SelfBlocker) continue;
        float4 endpoints = LOAD_TEXTURE2D(_PolygonEdgeTexture, int2(e, 0));
#else
        if ((int)_EdgeOwners[e] == (int)_SelfBlocker) continue;
        float4 endpoints = _PolygonEdges[e];
#endif
        float2 a = endpoints.xy;
        float2 edge = endpoints.zw - a;
        float2 offset = a - _FlashlightOrigin.xy;
        float divisor = ray.x * edge.y - ray.y * edge.x;
        if (abs(divisor) < 0.000001) continue;
        float t = (offset.x * edge.y - offset.y * edge.x) / divisor;
        float u = (offset.x * ray.y - offset.y * ray.x) / divisor;
        if (t > 0.00001 && t < 0.99999 && u >= 0.0 && u <= 1.0) return 0.0;
    }
    return 1.0;
}

float OceanIllumination(float2 worldPosition)
{
    float2 displacement = worldPosition - _FlashlightOrigin.xy;
    float circle = OceanCircle(length(displacement));
    float forward = OceanForwardLight(displacement);
    if (forward > 0.0) forward *= OceanTransmission(worldPosition);
    return 1.0 - (1.0 - circle) * (1.0 - forward);
}
#endif
