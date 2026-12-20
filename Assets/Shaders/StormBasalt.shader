Shader "PowerFantasy/Storm Basalt"
{
    Properties
    {
        _Armor ("Armor", Float) = 0
        _MetalTrim ("Polished bevel metal", Float) = 0
        _Stone ("Basalt surface", 2D) = "gray" {}
        _Tint ("Basalt tint", Color) = (0.85, 0.92, 1.0, 1)
        _Scale ("Tiles per meter", Range(0.025, 2)) = 0.16
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Stone);
            SAMPLER(sampler_Stone);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Scale;
                float _Armor;
                float _MetalTrim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 blend = abs(normal);
                blend *= blend;
                blend *= blend;
                blend /= max(0.001h, blend.x + blend.y + blend.z);
                float3 uv = lerp(input.positionWS, TransformWorldToObject(input.positionWS), _Armor) * _Scale;
                half3 alongX = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, uv.zy).rgb;
                half3 alongY = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, uv.xz).rgb;
                half3 alongZ = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, uv.xy).rgb;
                half3 albedo = (alongX * blend.x + alongY * blend.y + alongZ * blend.z) * _Tint.rgb;

                Light sun = GetMainLight();
                half sunlight = saturate(dot(normal, sun.direction));
                half3 fill = lerp(half3(0.42h, 0.45h, 0.53h), half3(0.67h, 0.70h, 0.74h), normal.y * 0.5h + 0.5h);
                half stoneBounce = saturate(dot(normal, half3(-0.55h, 0.62h, -0.56h))) * 0.42h;
                half3 light = fill + sun.color * sunlight * 0.85h + half3(1.0h, 0.74h, 0.48h) * stoneBounce;
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float glint = pow(saturate(dot(normal, normalize(view + float3(-0.65, 0.7, 0.28)))), 18);
                float3 warm = float3(1, 0.66, 0.36);
                float3 lit = albedo * light + warm * glint * (0.28 + _Armor * 0.95);
                float streak = 0.84 + 0.16 * sin(uv.y * 190);
                float metalEdge = pow(1 - saturate(dot(normal, view)), 3.2);
                float3 alloy = (_Tint.rgb * streak) * (0.25 + 0.68 * sunlight + 0.9 * stoneBounce)
                    + half3(1.0, 0.64, 0.29) * (1.3 * glint + 0.23 * metalEdge);
                lit = lerp(lit, alloy, _MetalTrim);
                lit += _Armor * (1 - _MetalTrim) * (albedo * (0.17 + 1.2 * stoneBounce) + float3(0.02, 0.21, 0.27)
                    * pow(1 - saturate(dot(normal, view)), 3));
                float distanceToEye = distance(input.positionWS, _WorldSpaceCameraPos);
                float haze = 1 - exp(-0.0026 * max(0, distanceToEye - 18));
                return half4(lerp(lit, float3(0.13, 0.18, 0.24), haze), 1);
            }
            ENDHLSL
        }
    }
}
