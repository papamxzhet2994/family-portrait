Shader "FamilyPortrait/CombatPressure"
{
    Properties
    {
        _DistortionStrength ("Refraction strength", Range(0, 1.5)) = 1
        _SpectralSeparation ("Overload color separation", Range(0, 1.5)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }

        Pass
        {
            Name "AirPressure"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _DistortionStrength;
                float _SpectralSeparation;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                // XYZ is the local displacement. W spans 1..2 across a lens, negative for overload.
                float4 pressure : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 pressure : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                float4 shifted = TransformObjectToHClip(input.positionOS + input.pressure.xyz);
                float2 offset = shifted.xy / shifted.w - output.positionCS.xy / output.positionCS.w;
                output.pressure = float3(offset * float2(.5, -.5 * _ProjectionParams.x), input.pressure.w);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (abs(input.pressure.z) < .5)
                    return input.color;

                float band = abs(input.pressure.z) - 1.0;
                half envelope = sin(PI * band);
                float2 offset = input.pressure.xy * _DistortionStrength;
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS) + offset * (envelope * (1.0 - 2.0 * band));
                half3 backdrop = SampleSceneColor(uv);
                if (input.pressure.z < 0.0)
                {
                    float2 separation = offset * (_SpectralSeparation * envelope);
                    backdrop.r = SampleSceneColor(uv + separation * .13).r;
                    backdrop.b = SampleSceneColor(uv - separation * .16).b;
                }
                return half4(lerp(backdrop, input.color.rgb, .12), input.color.a * envelope);
            }
            ENDHLSL
        }
    }
}
