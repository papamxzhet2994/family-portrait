Shader "FamilyPortrait/Intro/Dust motes"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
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
                half2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv * 2.0h - 1.0h;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half radiusSquared = dot(input.uv, input.uv);
                half falloff = exp2(-radiusSquared * 4.7h) * (1.0h - smoothstep(.47h, 1.0h, radiusSquared));
                half opacity = input.color.a * falloff;
                return half4(input.color.rgb * (opacity * 1.35h), opacity);
            }
            ENDHLSL
        }
    }
}

