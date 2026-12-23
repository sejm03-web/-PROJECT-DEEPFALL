// Thin coloured smoke curling out of an open portal (0.14.8). Soft at every edge, and gone before anyone walks into it.
Shader "Deepfall/PortalSmoke"
{
    Properties
    {
        _Colour("Colour", Color) = (0.3, 1, 0.4, 1)
        _Strength("Strength", Float) = 0.3
        _Shape("Width and height", Vector) = (3.4, 3.9, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Smoke"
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
                float4 _Shape;
                float _Strength;
            CBUFFER_END

            struct Input { float4 at : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Between { float4 at : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float phase : TEXCOORD3; };

            Between Vert(Input i)
            {
                Between o;
                o.world = TransformObjectToWorld(i.at.xyz);
                o.at = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.uv = i.uv;
                float3 middle = TransformObjectToWorld(float3(0, 0, 0));
                o.phase = middle.x * 3.1 + middle.z * 5.7;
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

            float Layers(float2 p)
            {
                return Noise(p) * 0.55 + Noise(p * 2.1 + 7.3) * 0.3 + Noise(p * 4.3 + 1.9) * 0.15;
            }

            half4 Frag(Between i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.uv * _Shape.xy + i.phase;
                float2 bent = float2(Layers(p * 0.7 + float2(t * 0.05, -t * 0.11)), Layers(p * 0.7 + float2(5.2, 1.3 - t * 0.09)));
                float n = Layers(p * 0.95 + bent * 1.7 - float2(0, t * 0.2));
                float2 from = (i.uv - 0.5) * 2;
                float edge = 1 - smoothstep(0.35, 1.0, length(from * float2(1.0, 0.96)));
                float3 eye = _WorldSpaceCameraPos - i.world;
                float far = length(eye);
                float facing = smoothstep(0.1, 0.5, abs(dot(normalize(i.normal), eye / far)));
                float a = smoothstep(0.42, 0.85, n) * edge * lerp(1.0, 0.55, i.uv.y) * facing * saturate((far - 0.5) / 1.3) * _Strength;
                float3 colour = lerp(float3(0.2, 0.2, 0.22), _Colour.rgb, 0.6) * (0.35 + 0.65 * n);
                return half4(colour, a);
            }
            ENDHLSL
        }
    }
}
