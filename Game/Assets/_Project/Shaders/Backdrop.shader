// The cavern round the hideout and the Fortress (0.12.11). Always drawn first and leaves no depth, so nothing is ever behind it.
Shader "Deepfall/Backdrop"
{
    Properties
    {
        _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _BaseMap("Shading", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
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

            half4 Frag(Between i) : SV_Target
            {
                return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
