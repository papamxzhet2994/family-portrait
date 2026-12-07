Shader "FamilyPortrait/Combat Mesh FX"
{
    Properties
    {
        [HDR] _Ink ("Ink and opacity", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Name "CombatMesh"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; half shade : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                half3 n = TransformObjectToWorldNormal(v.normal);
                half l = saturate(dot(n, half3(.39h, .81h, -.43h)));
                o.shade = max(.60h, v.color.r) * (.44h + .76h * l);
                return o;
            }

            half4 Frag(Varyings f) : SV_Target
            {
                half core = saturate((f.shade - .66h) * 1.72h);
                return half4(lerp(_Ink.rgb * f.shade, _Ink.rgb * .63h + .52h, core), _Ink.a);
            }
            ENDHLSL
        }
    }
}
