Shader "PowerFantasy/Storm Sky"
{
    Properties
    {
        _Panorama ("Storm panorama", 2D) = "gray" {}
        _Exposure ("Exposure", Range(0, 3)) = 1.02
        _YawOffset ("Panorama yaw", Range(-180, 180)) = -17
        _ElevationOffset ("Panorama elevation", Range(-30, 30)) = -6
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Panorama);
            SAMPLER(sampler_Panorama);
            CBUFFER_START(UnityPerMaterial)
                half _Exposure;
                float _YawOffset;
                float _ElevationOffset;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float2 uv = float2(frac(0.5 + atan2(direction.x, direction.z) / TWO_PI + _YawOffset / 360.0),
                    saturate(0.5 + asin(clamp(direction.y, -1.0, 1.0)) / PI + _ElevationOffset / 180.0));
                half3 sky = SAMPLE_TEXTURE2D(_Panorama, sampler_Panorama, uv).rgb;
                float edge = min(uv.x, 1.0 - uv.x);
                if (edge < 0.025)
                {
                    half3 left = SAMPLE_TEXTURE2D(_Panorama, sampler_Panorama, float2(0.025, uv.y)).rgb;
                    half3 right = SAMPLE_TEXTURE2D(_Panorama, sampler_Panorama, float2(0.975, uv.y)).rgb;
                    sky = lerp((left + right) * 0.5, sky, smoothstep(0.0, 0.025, edge));
                }
                half coolSide = smoothstep(-0.42, 0.13, direction.x);
                half luminance = dot(sky, half3(0.2126h, 0.7152h, 0.0722h));
                half3 slate = lerp(sky, luminance.xxx, 0.36h) * half3(0.76h, 0.93h, 1.14h);
                float3 sun = normalize(float3(-0.43, 0.38, 1));
                float separation = length(direction - sun);
                float3 clouds = lerp(sky, slate, max(coolSide, 1 - smoothstep(-0.15, 0.24, direction.y)));
                clouds *= 0.57 + 0.63 * smoothstep(0.09, 0.65, luminance);
                float shafts = pow(saturate(sin(atan2(direction.x - sun.x, sun.y - direction.y) * 28)), 6);
                clouds += shafts * float3(0.065, 0.04, 0.024) * exp(-separation * 3);
                float3 radiance = float3(1, 0.66, 0.35) * (1.55 * exp(-separation * 31) + 0.32 * exp(-separation * 6));
                float shade = smoothstep(-0.22, 0.41, direction.y);
                return half4((clouds * (0.44 + 0.34 * shade) + radiance) * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
