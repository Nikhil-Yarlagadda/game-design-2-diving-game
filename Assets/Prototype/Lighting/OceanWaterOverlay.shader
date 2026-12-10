Shader "Diving Prototype/Ocean Water Overlay"
{
    Properties
    {
        [HideInInspector] _PolygonEdgeTexture ("Polygon Edges", 2D) = "black" {}
        [HideInInspector] _PlayerHaloStrength ("Player Halo Strength", Range(0,1)) = 1
        [HideInInspector] _SelfBlocker ("Self Blocker", Float) = -1

        [Header(Glow)]
        _Color ("Tint", Color) = (0.26,0.65,0.75,1)
        _RippleIntensity ("Intensity", Range(0,3)) = 1.2
        _GlowSharpness ("Glow Sharpness", Range(1,40)) = 11
        _GlowCutoff ("Glow Cutoff", Range(0.01,0.9)) = 0.16

        [Header(Webs)]
        _LeftCellSize ("Left Cell Size (World Units)", Range(0.5,10)) = 2.5
        _LeftWebIntensity ("Left Web Intensity", Range(0,1)) = 1
        _RightCellSize ("Right Cell Size (World Units)", Range(0.5,10)) = 1.923077
        _RightWebIntensity ("Right Web Intensity", Range(0,1)) = 1
        _CellJitter ("Cell Irregularity", Range(0,1)) = 0.85
        _RightRotation ("Right Web Rotation (Degrees)", Range(-180,180)) = 36.8699

        [Header(Motion)]
        _LeftDriftSpeed ("Up-Left Drift Speed", Range(0,2)) = 0.32
        _RightDriftSpeed ("Up-Right Drift Speed", Range(0,2)) = 0.3
        _WobbleAmplitude ("Wobble Amplitude (World Units)", Range(0,0.6)) = 0.18
        _WobbleFrequency ("Wobble Spatial Frequency", Range(0,3)) = 1
        _WobbleSpeed ("Wobble Speed Multiplier", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One, Zero One
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define OCEAN_WATER_OVERLAY
            #include "OceanLighting.hlsl"
            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 worldPosition : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.worldPosition = world.xy;
                return output;
            }

            // Jitters one seed around the center of each Voronoi cell.
            float2 VoronoiSeed(float2 cell)
            {
                float3 hash = frac(cell.xyx * float3(.1031, .1030, .0973));
                hash += dot(hash, hash.yzx + 33.33);
                return .5 + _CellJitter * (frac((hash.xx + hash.yz) * hash.zy) - .5);
            }

            // Updates the two nearest squared distances with the seed from one neighboring cell.
            void AccumulateVoronoiSeed(float2 cell, float2 local, float2 neighbor, inout float2 nearestSq)
            {
                float2 seed = neighbor + VoronoiSeed(cell + neighbor) - local;
                float distanceSq = dot(seed, seed);
                nearestSq.y = min(nearestSq.y, max(nearestSq.x, distanceSq));
                nearestSq.x = min(nearestSq.x, distanceSq);
            }

            // The distance gap spreads the glow where several sites are nearly equidistant.
            float VoronoiGlow(float2 position, float cellSize)
            {
                float2 lattice = position / cellSize;
                float2 cell = floor(lattice);
                float2 local = frac(lattice);
                float2 nearestSq = 10.0;

                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        AccumulateVoronoiSeed(cell, local, float2(x, y), nearestSq);
                    }
                }

                // Check the outer ring only if one of its seeds could be closer than the current runner-up.
                float2 toCellEdge = min(local, 1.0 - local);
                float outerBound = 1.0 + min(toCellEdge.x, toCellEdge.y) + .5 * (1.0 - _CellJitter);
                [branch] if (nearestSq.y > outerBound * outerBound)
                {
                    [unroll] for (int x = -2; x <= 2; x++)
                    {
                        AccumulateVoronoiSeed(cell, local, float2(x, -2), nearestSq);
                        AccumulateVoronoiSeed(cell, local, float2(x, 2), nearestSq);
                    }
                    [unroll] for (int y = -1; y <= 1; y++)
                    {
                        AccumulateVoronoiSeed(cell, local, float2(-2, y), nearestSq);
                        AccumulateVoronoiSeed(cell, local, float2(2, y), nearestSq);
                    }
                }

                float distanceGap = (sqrt(nearestSq.y) - sqrt(nearestSq.x)) * cellSize;
                float glow = exp(-_GlowSharpness * distanceGap);
                // Give each exponential glow a finite footprint before scaling its intensity.
                return saturate((glow - _GlowCutoff) / (1.0 - _GlowCutoff));
            }

            // Slides the webs in world space before rotating the right web's lattice.
            float RippleOverlap(float2 position, float time)
            {
                const float diagonal = .70710678;
                float2 left = position - time * _LeftDriftSpeed * float2(-diagonal, diagonal);
                float2 right = position - time * _RightDriftSpeed * float2(diagonal, diagonal);
                float wobbleTime = time * _WobbleSpeed;
                float2 wobble = _WobbleAmplitude * sin(float2(
                    dot(position, float2(.78, 1.16)) * _WobbleFrequency + wobbleTime * .85,
                    dot(position, float2(-1.01, .68)) * _WobbleFrequency - wobbleTime * .72));
                right -= wobble;
                float sine, cosine;
                sincos(radians(_RightRotation), sine, cosine);
                float2 rotated = float2(dot(right, float2(cosine, -sine)), dot(right, float2(sine, cosine)));

                float leftGlow = VoronoiGlow(left + wobble, _LeftCellSize);
                float rightGlow = VoronoiGlow(rotated + float2(38.0, 16.0), _RightCellSize);
                return min(leftGlow * _LeftWebIntensity, rightGlow * _RightWebIntensity);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float light = OceanIllumination(input.worldPosition);
                if (light < .001) return half4(0,0,0,0);
                float time = _OceanTime * _WaterSpeed;
                float overlap = RippleOverlap(input.worldPosition, time);
                return half4(_Color.rgb * (_Color.a * _RippleIntensity * overlap), _WaterStrength * light);
            }
            ENDHLSL
        }
    }
}
