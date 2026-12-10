Shader "Sunken Contract/Terminal CRT"
{
    Properties
    {
        _Curvature ("Curvature", Range(0, 0.08)) = 0.038
        _ScanlineStrength ("Scanline Strength", Range(0, 0.3)) = 0.17
        _ScanlineCount ("Scanlines per Screen", Range(60, 360)) = 190
        _FringePixels ("Color Fringe at 1080p (Pixels)", Range(0, 2)) = 0.8
        _GlitchStrength ("Glitch Strength", Range(0, 0.02)) = 0.006
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Terminal CRT"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Curvature;
                float _ScanlineStrength;
                float _ScanlineCount;
                float _FringePixels;
                float _GlitchStrength;
            CBUFFER_END

            // Maps the visible glass to the unwarped terminal and matches pointer hit testing.
            float2 Warp(float2 screenPosition)
            {
                float curvature = clamp(_Curvature, 0.0, 0.08);
                return screenPosition * (1.0 + curvature * (0.25 + screenPosition.yx * screenPosition.yx));
            }

            // Produces sparse horizontal tears with a short envelope and no brightness flashes.
            float TearOffset(float screenY)
            {
                float cycle = _Time.y / 7.5;
                float pulse = 1.0 - smoothstep(0.012, 0.033, frac(cycle));
                float band = screenY * 23.0 + frac(floor(cycle) * 0.61803399);
                float pattern = frac(floor(band) * 0.75487766 + floor(cycle) * 0.56984029);
                return _GlitchStrength * pulse * step(0.89, pattern) * cos(pattern * 113.0);
            }

            // Composites the CRT glass, color separation, interference, and scanline modulation.
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 screenUV = input.texcoord;
                float2 warped = Warp(screenUV * 2.0 - 1.0);
                float2 sourceUV = warped * 0.5 + 0.5;
                float edge = 1.0 - max(abs(warped.x), abs(warped.y));
                float glass = smoothstep(0.0, max(fwidth(edge), 0.0001), edge);

                sourceUV.x += TearOffset(screenUV.y);
                float2 fringe = _FringePixels / 1080.0 * warped *
                    float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1.0);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sourceUV);
                color.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sourceUV + fringe).r;
                color.g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sourceUV - fringe).g;
                color.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, sourceUV + fringe).b;

                float scanlinePhase = sourceUV.y * _ScanlineCount;
                float lineContrast = 1.0 - smoothstep(0.25, 0.5, fwidth(scanlinePhase));
                float shade = 1.0 - _ScanlineStrength * lineContrast * (0.5 + 0.5 * cos(TWO_PI * scanlinePhase));
                return half4(color.rgb * shade * glass, lerp(1.0, color.a, glass));
            }
            ENDHLSL
        }
    }
}
