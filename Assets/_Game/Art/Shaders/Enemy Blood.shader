Shader "Family Portrait/Enemy Blood"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 offset = input.uv * 2.0 - 1.0;
                float angle = atan2(offset.y, offset.x);
                float edge = 0.72 + 0.075 * cos(angle * 5.0) + 0.1 * sin(angle * 3.0);
                float spots = max(0.10 - length(offset - float2(0.77, -0.5)),
                                  0.065 - length(offset - float2(-0.74, 0.59)));
                float mask = max(edge - length(offset), spots);
                clip(mask);
                half cover = saturate(mask * 11.0);
                half patch = 0.88 + 0.12 * sin(offset.x * 17.0 + offset.y * 13.0) * sin(offset.y * 11.0);
                return half4(input.color.rgb * lerp(0.59, 1.0, cover) * patch, input.color.a * lerp(0.45, 1.0, cover));
            }
            ENDHLSL
        }
    }
}
