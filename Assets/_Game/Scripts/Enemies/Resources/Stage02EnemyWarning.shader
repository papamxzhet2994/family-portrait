Shader "FamilyPortrait/Enemy Warning"
{
    Properties
    {
        _PaperGrain ("Paper grain", Range(0, 0.7)) = 0.28
        _Refraction ("Pressure refraction", Range(0, 1.5)) = 1
        _CombatMasks ("Combat masks (Kenney CC0)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "EnemyWarning"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_CombatMasks);
            SAMPLER(sampler_CombatMasks);

            CBUFFER_START(UnityPerMaterial)
                half _PaperGrain;
                float _Refraction;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float4 brush : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 brush : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.brush = input.brush;
                output.color = input.color;
                return output;
            }

            half Grain(float3 cell)
            {
                float3 p = frac(cell * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 ink = input.color;
                float mode = input.brush.z;
                if (mode < .5)
                    return ink;

                float2 uv = input.brush.xy;
                half grain = Grain(floor(input.positionWS * 54.0));
                half mottling = Grain(floor(input.positionWS * 17.0));
                float2 offset = uv * 2.0 - 1.0;
                if (mode < 1.5)
                {
                    half edge = 1.0 - smoothstep(.44, 1.0, abs(offset.x) + mottling * .17);
                    ink.a *= edge * lerp(1.0 - _PaperGrain, 1.0, grain);
                    return ink;
                }

                if (mode < 2.5)
                {
                    half body = saturate(1.05 - dot(offset, offset) * (1.08 + mottling * .48));
                    ink.a *= body * body * lerp(1.0 - _PaperGrain, 1.0, grain);
                    ink.rgb *= lerp(.69, 1.0, mottling);
                    return ink;
                }

                if (mode > 3.5)
                {
                    float tile = clamp(round(mode) - 4.0, 0.0, 3.0);
                    float2 atlasUV = float2((tile + uv.x) * .25, uv.y);
                    half mask = SAMPLE_TEXTURE2D(_CombatMasks, sampler_CombatMasks, atlasUV).r;
                    ink.a *= mask * lerp(.71, 1.0, grain);
                    return ink;
                }

                half fold = sin(PI * uv.y);
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float bend = fold * offset.y * input.brush.w * _Refraction;
                half3 backdrop = SampleSceneColor(screen + float2(offset.x * .0032, .009) * bend);
                return half4(lerp(backdrop, ink.rgb, .18), ink.a * fold);
            }
            ENDHLSL
        }
    }
}
