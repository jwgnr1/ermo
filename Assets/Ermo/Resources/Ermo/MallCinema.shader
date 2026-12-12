Shader "Ermo/Mall Cinema"
{
    Properties
    {
        _MainTex ("Security feed", 2D) = "white" {}
        _Tint ("Monitor tint", Color) = (0.82, 0.88, 0.80, 1)
        _Brightness ("Brightness", Float) = 1.75
        _Glitch ("Glitch (0 normal, 1 anomaly)", Range(0,1)) = 0
        _GlitchIntensity ("Glitch intensity", Float) = 1
        _PixelSize ("Pixel size", Float) = 2.2
        _Noise ("Grain", Range(0,1)) = 0.035
        _Scanline ("Scanline", Range(0,1)) = 0.14
        _Vignette ("Vignette", Range(0,1)) = 0.40
        _CrackReveal ("Crack reveal", Range(0,1)) = 0
        _CrackSize ("Crack size (u, v)", Vector) = (0.06, 0.82, 0, 0)
        _CrackCenter ("Crack center", Vector) = (0.5, 0.5, 0, 0)
        _CrackGlow ("Crack glow", Float) = 0.35
        _Seed ("Seed", Float) = 0
        _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Brightness;
                float _Glitch;
                float _GlitchIntensity;
                float _PixelSize;
                float _Noise;
                float _Scanline;
                float _Vignette;
                float _CrackReveal;
                float4 _CrackSize;
                float4 _CrackCenter;
                float _CrackGlow;
                float _Seed;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y;
                float glitch = saturate(_Glitch) * _GlitchIntensity;
                float seed = _Seed;

                // Low-resolution security-camera sampling: the shader, not the
                // imported texture, is what makes every feed look like 1985 tape.
                float2 grid = float2(240.0, 150.0) / max(1.0, _PixelSize);
                float2 puv = (floor(uv * grid) + 0.5) / grid;

                // Anomalous tape: horizontal tear bands and a slow vertical roll.
                float bandId = floor(uv.y * 24.0 + time * 4.0);
                float band = step(0.86, Hash(float2(bandId, seed)));
                float tear = (Hash(float2(bandId, seed + 7.0)) - 0.5) * 0.10 * glitch * band;
                puv.x += tear;
                puv.y += (Hash(float2(floor(time * 7.0), seed + 3.0)) - 0.5) * 0.004 * glitch;

                // RGB split only while the signal is broken.
                float split = 0.006 * glitch;
                half3 feed;
                feed.r = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, puv + float2(split, 0)).r;
                feed.g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, puv).g;
                feed.b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, puv - float2(split, 0)).b;

                // Faded surveillance monitor: desaturate, then tint.
                half luminance = dot(feed, half3(0.299, 0.587, 0.114));
                half3 color = lerp(half3(luminance, luminance, luminance), feed, 0.35);
                color *= _Tint.rgb;

                // Grain, scanlines and a soft CRT vignette. The grain modulates
                // the picture instead of being added to it, so dark areas do not
                // turn into salt-and-pepper noise; under glitch a little additive
                // static is mixed back in.
                float grain = Hash(floor(uv * float2(420.0, 260.0)) + seed + floor(time * 23.0));
                color *= 1.0 + (grain - 0.5) * _Noise * (1.0 + glitch * 1.4) * 2.0;
                color += (grain - 0.5) * 0.02 * glitch;
                float scan = 0.5 + 0.5 * sin(uv.y * 620.0 + time * 1.5);
                color *= 1.0 - _Scanline * 0.35 * (1.0 - scan);
                float2 centered = uv - 0.5;
                color *= saturate(1.0 - dot(centered, centered) * _Vignette * 2.4);

                // Sparse horizontal dropout bands across the picture.
                float block = Hash(float2(bandId, seed + 21.0));
                color += (block - 0.5) * 0.16 * glitch * band * step(0.5, block);
                color *= 1.0 - 0.10 * glitch *
                    (Hash(float2(floor(time * 3.0), seed + 11.0)) - 0.5);

                // A hairline crack in the tube. It only becomes readable close up
                // (the script feeds _CrackReveal from the player distance) and,
                // once fully revealed, clips pixels so the transition corridor
                // behind shows through and the screen can be crossed.
                float jag = (Hash(float2(floor(uv.y * 42.0), seed)) - 0.5) * _CrackSize.x * 0.55;
                float halfWidth = max(0.0005, _CrackSize.x * 0.5);
                float crack = 1.0 - smoothstep(0.0, halfWidth,
                    abs(uv.x - _CrackCenter.x + jag));
                float vertical = step(_CrackCenter.y - _CrackSize.y * 0.5, uv.y) *
                    step(uv.y, _CrackCenter.y + _CrackSize.y * 0.5);
                crack *= vertical;
                float reveal = saturate(_CrackReveal) * crack;
                color += half3(0.72, 0.86, 1.0) * reveal * _CrackGlow;
                color *= 1.0 - 0.55 * saturate(_CrackReveal) * (1.0 - crack);
                clip(0.55 - reveal);

                color *= _Brightness;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
