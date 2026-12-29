Shader "FamilyPortrait/Environment/GarlandHalo"
{
    Properties { _Warmth("Warm glow", Color) = (1, .52, .20, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+25" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Local glass halo"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Warmth;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; half2 offset : TEXCOORD0; };
            Varyings Vert(float3 center : POSITION, float2 offset : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(center);
                // Optical air glow, not geometry projected onto the wall.
                // Keep it close to the glass and depth-tested against furniture.
                float3 direction = normalize(_WorldSpaceCameraPos - world);
                float3 billboard = mul((float3x3)UNITY_MATRIX_I_V, float3(offset * .245, 0));
                o.position = TransformWorldToHClip(world + billboard + direction * .020);
                o.offset = offset;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half distance2 = dot(i.offset, i.offset);
                half falloff = saturate(1 - distance2);
                // Soft, small warm halo only. No hard outer circle or global post changes.
                half opacity = falloff * falloff * .28;
                return half4(_Warmth.rgb * _Warmth.a * opacity, 0);
            }
            ENDHLSL
        }
    }
}
