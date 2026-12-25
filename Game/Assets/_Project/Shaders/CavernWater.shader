// Water and light in the hub's cave (0.18.2): falling water (kind 0), a glowing pool (1) and a shaft of daylight (2).
Shader "Deepfall/CavernWater"
{
    Properties
    {
        _Colour("Colour", Color) = (0.3, 0.6, 0.9, 1)
        _Strength("Strength", Float) = 0.6
        _Kind("Kind", Float) = 0
        _Speed("Speed", Float) = 1.6
        _Fade("Bottom and top, in the world", Vector) = (0, 10, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Colour;
                float4 _Fade;
                float _Strength;
                float _Kind;
                float _Speed;
            CBUFFER_END

            struct Input { float4 at : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Between { float4 at : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            Between Vert(Input i)
            {
                Between o;
                o.world = TransformObjectToWorld(i.at.xyz);
                o.at = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.uv = i.uv;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(127.31, 311.77));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(c), Hash(c + float2(1, 0)), f.x), lerp(Hash(c + float2(0, 1)), Hash(c + 1), f.x), f.y);
            }

            half4 Frag(Between i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 eye = _WorldSpaceCameraPos - i.world;
                float far = length(eye);
                float facing = abs(dot(normalize(i.normal), eye / far));
                if (_Kind < 0.5 || _Kind > 2.5)
                {
                    float across = (i.world.x + i.world.z * 0.7) * 7.0;
                    float streak = Noise(float2(across, i.world.y * 0.55 + t * 2.4)) * 0.6 + Noise(float2(across * 2.7, i.world.y * 1.3 + t * 4.1)) * 0.4;
                    float ends = smoothstep(_Fade.x, _Fade.x + 1.2, i.world.y) * smoothstep(0, 0.4, _Fade.y - i.world.y);
                    if (_Kind > 2.5)
                    {
                        // Hung on a card: it frays towards its edges.
                        float in_ = 1 - abs(i.uv.x * 2 - 1);
                        ends *= smoothstep(0.02, 0.5, in_ + (streak - 0.5) * 0.5);
                    }

                    return half4(_Colour.rgb * (0.55 + 1.1 * streak * streak), saturate(smoothstep(0.2, 0.75, streak) + 0.25) * _Strength * ends);
                }

                if (_Kind < 1.5)
                {
                    float r = length(i.world.xz);
                    float2 p = i.world.xz * 2.6;
                    float wave = Noise(p + float2(t * 0.35, -t * 0.22)) * 0.5 + Noise(p * 2.3 - float2(t * 0.3, t * 0.42)) * 0.5;
                    float line_ = smoothstep(0.1, 0.0, abs(wave - 0.5));
                    float rings = 0.5 + 0.5 * sin(r * 16.0 - t * 5.0);
                    return half4(_Colour.rgb * (0.5 + 0.35 * wave + 0.9 * line_ + 0.12 * rings), _Strength);
                }

                // Soft at its edges, with dust turning in it, and nothing at all once the eye is inside.
                float dust = Noise(i.world.xy * 0.8 + float2(t * 0.1, -t * 0.16)) * 0.6 + Noise(i.world.zy * 2.2 - float2(t * 0.12, t * 0.1)) * 0.4;
                float high = saturate((i.world.y - _Fade.x) / (_Fade.y - _Fade.x));
                float a = facing * facing * smoothstep(0.0, 0.12, high) * lerp(0.45, 1.0, high) * (0.6 + 0.8 * dust) * saturate((far - 1.0) / 4.0) * _Strength;
                return half4(_Colour.rgb, a);
            }
            ENDHLSL
        }
    }
}
