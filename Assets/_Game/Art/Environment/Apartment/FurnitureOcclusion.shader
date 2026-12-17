Shader "FamilyPortrait/Furniture Occlusion"
{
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
                return half4(lerp(half3(.33,.31,.32), half3(1,1,1),shade), 1);
            }
            ENDHLSL
        }
    }
}
