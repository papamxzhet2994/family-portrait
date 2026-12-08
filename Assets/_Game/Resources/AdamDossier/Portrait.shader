Shader "Hidden/FamilyPortrait/AdamDossier"
{
    Properties
    {
        _BaseMap ("Source Atlas", 2D) = "white" {}
        _BaseColor ("Source Tint", Color) = (1,1,1,1)
        _Cutoff ("Source Alpha Cutoff", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Archive Portrait"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Interpolants
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalVS : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Cutoff;
            CBUFFER_END

            Interpolants Vertex(Attributes input)
            {
                Interpolants output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(input.normalOS), true);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Interpolants input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);
                half3 n = normalize(input.normalVS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half key = saturate(dot(n, half3(-0.49, 0.63, 0.59)));
                half rim = saturate(dot(n, half3(0.82, 0.45, -0.35)));
                half3 light = half3(0.42, 0.42, 0.45) +
                    key * half3(0.82, 0.71, 0.58) + rim * half3(0.20, 0.26, 0.35);
                return half4(albedo.rgb * light, 1);
            }
            ENDHLSL
        }
    }
}
