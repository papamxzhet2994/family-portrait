Shader "FamilyPortrait/Furniture Occlusion"
{
    Properties { _ContactOpacity ("Contact opacity", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent-55" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend Zero SrcColor ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _ContactOpacity;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = abs(i.uv);
                float r = dot(d*d, d*d);
                float shade = smoothstep(.01,.94,r);
                half3 occlusion = lerp(half3(.33,.31,.32), half3(1,1,1),shade);
                // The original apartment material keeps opacity=1. The School
                // renderer alone uses a softer strength for open-legged desks.
                return half4(lerp(half3(1,1,1),occlusion,_ContactOpacity), 1);
            }
            ENDHLSL
        }
    }
}
