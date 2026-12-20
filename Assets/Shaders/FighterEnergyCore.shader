Shader "PowerFantasy/Fighter Energy Core"
{
    Properties
    {
        [HDR] _CoreTint ("Core plasma tint", Color) = (0.08, 0.76, 1, 1)
        _Eclipse ("Dark eclipse center", Range(0,1)) = 0
        _HitFlash ("Hit flash", Range(0,1)) = 0
        _RearOpen ("Warden rear exposed", Range(0,1)) = 0
        _ExposureDirection ("Warden forward (world)", Vector) = (0,0,1,0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreTint;
                float _Eclipse;
                float _HitFlash;
                float _RearOpen;
                float4 _ExposureDirection;
            CBUFFER_END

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
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float facing = saturate(dot(normalize(input.normalWS), view));
                float3 flow = localPoint * 9 + sin(localPoint.yzx * 7 + time * 1.3);
                float strands = pow(saturate(1 - abs(dot(sin(flow), cos(flow.zxy + time * 0.62)))), 5);
                float smallerVeins = pow(saturate(1 - abs(dot(sin(flow * 1.55), cos(flow.yxz - time * 0.44)))), 8);
                float heart = pow(facing, 35);
                float rim = pow(1 - facing, 2.25);
                float3 tint = _CoreTint.rgb;
                // The center still carries hue at long range, even if the core is just a few pixels.
                float3 plasma = tint * (0.42 + strands * 1.08 + smallerVeins * 0.25 + 2.7 * rim + 0.9 * heart);
                plasma += (heart * 0.42 + strands * 0.19 + rim * 0.42) * lerp(tint, 1, 0.24);
                float eclipseRim = pow(1 - facing, 3.4);
                float3 eclipse = float3(0.013, 0.010, 0.025) + tint * (3.8 * eclipseRim + strands * 0.037);
                float rear = smoothstep(0.0, 0.67, -dot(normalize(input.normalWS), _ExposureDirection.xyz));
                float veins = 0.52 + strands * 2.4 + smallerVeins * 0.65;
                eclipse += _RearOpen * rear * veins * float3(2.6, 1.62, 0.61);
                float3 energy = lerp(plasma, eclipse, _Eclipse);
                return half4(lerp(energy, float3(3.0, 2.45, 1.75), _HitFlash), 1);
            }
            ENDHLSL
        }
    }
}
