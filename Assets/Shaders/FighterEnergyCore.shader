Shader "PowerFantasy/Fighter Energy Core"
{
    Properties { _Amber ("Amber core", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Amber;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 localPoint = input.positionOS * 2.0;
                float time = _Time.y;
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(normalize(input.normalWS), view));
                float3 flow = localPoint * 9 + sin(localPoint.yzx * 7 + time * 1.3);
                float strands = pow(saturate(1 - abs(dot(sin(flow), cos(flow.zxy + time * 0.62)))), 5);
                float heart = pow(facing, 47);
                float rim = pow(1 - facing, 2.2);
                float3 tint = lerp(float3(0.08, 0.76, 1), float3(1, 0.075, 0.004), _Amber);
                float3 energy = tint * (0.13 + strands * 0.92 + 4 * rim + 1.6 * heart);
                energy += (heart * 1.7 + rim * 0.8 + strands * 0.38) * lerp(1, tint, _Amber);
                return half4(energy * (1 + _Amber * 2), 1);
            }
            ENDHLSL
        }
    }
}
