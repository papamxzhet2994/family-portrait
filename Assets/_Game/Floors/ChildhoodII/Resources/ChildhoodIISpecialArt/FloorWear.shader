Shader "FamilyPortrait/ChildhoodIIFloorWear"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Surface wear"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }
            float4 Frag(Varyings input) : SV_Target
            {
                // Darken the actual lit floor, not the environment's ambient colour.
                // Zero alpha is an exact identity blend: edges disappear into the surface.
                float3 tint = lerp(float3(1,1,1),saturate(input.color.rgb),saturate(input.color.a));
                return float4(tint,1);
            }
            ENDHLSL
        }
    }
}
