Shader "FamilyPortrait/Intro/Candle Flame"
{
    Properties
    {
        [NoScaleOffset] _FlameRamp ("Flame Color and Opacity", 2D) = "white" {}
        _Heat ("Emission", Range(0, 8)) = 3.2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }

        Pass
        {
            Name "CandleFlame"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FlameRamp);
            SAMPLER(sampler_FlameRamp);
            CBUFFER_START(UnityPerMaterial)
                float _Heat;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float phase : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 anchor = TransformObjectToWorld(float3(0, 0, 0));
                float seed = dot(anchor.xz, float2(41.87, 67.21));
                float phase = _Time.y * 12.0 + seed;
                float tip = input.uv.y * input.uv.y;
                float3 position = input.positionOS.xyz;
                position.xz += tip * 0.13 * float2(sin(phase - 2.4 * tip),
                                                   cos(0.71 * phase + 1.8 * tip));
                position.y += tip * 0.08 * sin(1.37 * phase + 0.9);
                output.positionWS = TransformObjectToWorld(position);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.phase = phase;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half height = saturate(input.uv.y);
                half face = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                half4 ramp = SAMPLE_TEXTURE2D(_FlameRamp, sampler_FlameRamp, input.uv);
                half core = smoothstep(0.18h, 0.78h, face) * smoothstep(0.10h, 0.22h, height)
                          * (1.0h - smoothstep(0.57h, 0.97h, height));
                half foot = (1.0h - smoothstep(0.03h, 0.18h, height)) * smoothstep(0.0h, 0.06h, height);
                half shimmer = 1.0h + 0.09h * sin(input.phase - 3.1h * height)
                                    + 0.06h * sin(1.71h * input.phase + 4.0h * height);
                half3 edgeColor = ramp.rgb * half3(1.0h, 0.69h, 0.56h);
                half3 color = lerp(edgeColor, half3(1.0h, 0.91h, 0.62h), core);
                color = lerp(color, half3(0.16h, 0.38h, 1.0h), foot * 0.64h);
                half opacity = ramp.a * smoothstep(0.0h, 0.67h, face);
                return half4(color * (_Heat * shimmer * opacity), opacity * 0.91h);
            }
            ENDHLSL
        }
    }
}
