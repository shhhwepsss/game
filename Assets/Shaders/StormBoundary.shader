Shader "PowerFantasy/Storm Boundary"
{
    Properties
    {
        _Strength ("Boundary strength", Range(0,1)) = 0.6
        _Streak ("Render streak", Float) = 0
        _Wake ("Blade wake", Float) = 0
        _Halo ("Core halo", Float) = 0
        _Vista ("Render distant shell", Float) = 0
        [HDR] _Color ("Boundary color", Color) = (0.12, 0.88, 1.65, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Strength;
                half _Streak;
                half _Vista;
                half _Halo;
                half _Wake;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                if (_Halo > 0)
                {
                    float3 center = TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
                    center.xy += input.positionOS.xy * _Halo;
                    output.positionCS = TransformWViewToHClip(center);
                }
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                if (_Halo > 0)
                {
                    float radius = length(uv);
                    float glow = exp(-radius * 5.4) + 0.26 * exp(-abs(radius - 0.31) * 40);
                    float flare = exp(-abs(uv.y) * 54 - abs(uv.x) * 3);
                    return half4(_Color.rgb, (glow + flare * 0.37) * (1 - smoothstep(0.7, 1, radius)));
                }
                if (_Wake > 0)
                {
                    float along = input.uv.y * 0.5 + 0.5;
                    float crossFlow = uv.x + 0.09 * sin(along * 7 - _Time.y * 1.6);
                    float threads = pow(abs(cos(crossFlow * 14 + sin(along * 9 + _Time.y))), 16);
                    float veil = saturate(1 - abs(crossFlow)) * (1 - along);
                    return half4(_Color.rgb, veil * veil * (0.17 + threads * 0.34));
                }
                if (_Streak > 0.5h)
                {
                    float2 feather = 1.0 - abs(uv);
                    return half4(_Color.rgb, feather.x * feather.y * _Strength);
                }
                if (_Vista > 0.5h)
                {
                    float2 ribbon = (uv + 1.0) * 0.5;
                    ribbon.x += 0.017 * sin(ribbon.y * 19 + ribbon.x * 14);
                    float core = exp(-29.0 * abs(ribbon.x));
                    float edge = 1.0 - smoothstep(0.02, 0.09, abs(frac(ribbon.y * 22.0 - ribbon.x * 2.4) - 0.5));
                    float grains = smoothstep(0.92, 0.99, sin(ribbon.y * 481.0 + ribbon.x * 18.0));
                    float ribbonFade = (1.0 - ribbon.x) * (1.0 - ribbon.x);
                    return half4(_Color.rgb, _Strength * (core * 0.54 + ribbonFade * (0.06 + edge * 0.055 + grains * 0.13)));
                }
                float radius = length(uv);
                float fade = 1.0 - smoothstep(0.35, 1.0, radius);
                float wave = abs(frac(radius * 4.0 - _Time.y * 0.58) - 0.5);
                float arcs = 1.0 - smoothstep(0.018, 0.08, wave);
                float lines = 1.0 - smoothstep(0.012, 0.033,
                    abs(frac((uv.x + uv.y * 0.32) * 13.0) - 0.5));
                half alpha = fade * _Strength * (0.028 + arcs * 0.16 + lines * 0.065);
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
