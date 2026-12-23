// A way down (0.12.11): light turning slowly into a dark middle.
Shader "Deepfall/Portal"
{
    Properties
    {
        [HDR] _Colour("Colour", Color) = (0.3, 1, 0.4, 1)
        _Shape("Width and height", Vector) = (2.2, 3.2, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Portal"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Colour;
                float4 _Shape;
            CBUFFER_END

            struct Input { float4 at : POSITION; float2 uv : TEXCOORD0; };
            struct Between { float4 at : SV_POSITION; float2 uv : TEXCOORD0; };

            Between Vert(Input i)
            {
                Between o;
                o.at = TransformObjectToHClip(i.at.xyz);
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

            float Layers(float2 p)
            {
                return Noise(p) * 0.55 + Noise(p * 2.1 + 7.3) * 0.3 + Noise(p * 4.3 + 1.9) * 0.15;
            }

            float2 Turned(float2 p, float a)
            {
                float s = sin(a), c = cos(a);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            half4 Frag(Between i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Shape.xy;
                float2 q = p * float2(1.25, 0.85);
                float r = length(q), t = _Time.y;
                float a = Layers(Turned(q, 2.3 / (r + 0.35) + t * 0.32) * 2.6);
                float b = Layers(Turned(q, 3.4 / (r + 0.45) + t * 0.55) * 4.2 + 11.0);
                float arms = smoothstep(0.36, 0.78, a) * 0.8 + smoothstep(0.5, 0.86, b) * 0.6;
                float rim = smoothstep(0.35, 1.45, r), middle = smoothstep(0.08, 0.6, r);
                float light = 0.05 + arms * middle * 0.6 + rim * 0.16;
                float3 colour = _Colour.rgb * light * 0.9 + pow(saturate(arms - 0.55), 2.0) * middle * 0.06;
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
