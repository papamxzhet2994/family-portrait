Shader "FamilyPortrait/Psyche/LampSpill"
{
    Properties
    {
        _Tint ("Lamp", Color) = (1,.62,.31,.23)
        _Contact ("Contact", Range(0,1)) = .55
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Soft threshold"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Contact;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; half2 uv : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(p);
                o.uv = p.xy*2;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half d = dot(i.uv,i.uv);
                half falloff = saturate(1-d);
                half weight = saturate(1-4*d);
                half edge = saturate(1.7-6*d);
                return half4(_Tint.rgb * _Tint.a * falloff * falloff * (1-edge*.88), _Contact * (weight*.5+edge*.5));
            }
            ENDHLSL
        }
    }
}
