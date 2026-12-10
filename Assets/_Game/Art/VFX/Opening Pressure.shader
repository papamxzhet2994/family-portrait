Shader "FamilyPortrait/OpeningPressure"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Name "Photographed air pressure"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Vertex
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };
            struct Fragment
            {
                float4 positionCS : SV_POSITION;
                float2 radial : TEXCOORD0;
                float wave : TEXCOORD1;
                half strength : TEXCOORD2;
            };

            Fragment Vert(Vertex input)
            {
                Fragment o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.radial = normalize(input.positionOS.xy + float2(.001, .001));
                o.wave = input.positionOS.z;
                o.strength = input.color.a;
                return o;
            }

            half4 Frag(Fragment input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                half ridge = smoothstep(.08h,.60h,input.strength);
                float ripple = sin(input.wave * 12.0 + input.radial.y * 5.0);
                float2 shift = input.radial * (.003 + .0045 * abs(ripple)) * ridge;
                half3 bent = SampleSceneColor(saturate(uv + shift));
                half3 straight = SampleSceneColor(uv);
                half3 seen = lerp(straight,bent,.9h);
                // Only a narrow cool reflection, not an opaque, white shock ring.
                seen += half3(.07,.12,.17) * ridge * (.55h+.45h*ripple);
                return half4(seen, ridge*.76h);
            }
            ENDHLSL
        }
    }
}