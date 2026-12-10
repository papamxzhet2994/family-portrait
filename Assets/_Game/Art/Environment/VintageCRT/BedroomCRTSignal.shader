Shader "FamilyPortrait/Intro Bedroom CRT Signal"
{
    Properties
    {
        [MainTexture] _BaseMap("Original CRT picture", 2D) = "black" {}
        _SignalStrength("Signal motion strength", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _SignalStrength;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float phase = frac(i.uv.y - t * .38);
                float sweep = 1.0 - smoothstep(.015, .16, min(phase, 1.0 - phase));
                float row = floor(i.uv.y * 68.0);
                float drift = sin(row * .7 + t * 1.8);
                float2 uv = i.uv + float2(drift * sweep * .008 * _SignalStrength, 0);
                half3 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                // Low-amplitude movement, never hard cuts to black or full-screen flashes.
                float pulse = .095 * sin(t * 4.0) + .035 * sin(t * 6.6);
                return half4(picture * (1.0 + _SignalStrength * (pulse + .23 * sweep))
                    + half3(.012, .032, .030) * sweep * _SignalStrength, 1);
            }
            ENDHLSL
        }
    }
}
