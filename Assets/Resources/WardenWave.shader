Shader "PowerFantasy/Warden Wave"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.62, 0.22, 0.2)
        _Striping ("Hatched surface", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Striping;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float hatchCoordinate = (input.uv.x + input.uv.y * 1.24) * 0.42;
                float phase = frac(hatchCoordinate);
                float antialias = max(fwidth(hatchCoordinate), 0.015);
                float hatch = 1 - smoothstep(0.055, 0.055 + antialias, min(phase, 1 - phase));
                return half4(_Color.rgb, _Color.a * lerp(1, 0.29 + hatch * 0.71, _Striping));
            }
            ENDHLSL
        }
    }
}
