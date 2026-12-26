Shader "FamilyPortrait/MemoryProjectorBeam"
{
    Properties
    {
        _Color ("Lamp colour", Color) = (1, 0.73, 0.38, 1)
        _Intensity ("Air glow", Range(0,0.3)) = 0.09
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Name "Air"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Feather both edges and taper the beam; avoid drawing solid triangles.
                half edge = smoothstep(0, .30, i.uv.x) * smoothstep(0, .30, 1-i.uv.x);
                half lengthFade = smoothstep(0, .08, i.uv.y) * smoothstep(0, .20, 1-i.uv.y);
                half grain = .92 + .08 * sin(i.uv.y * 47 + i.uv.x * 17);
                return half4(_Color.rgb, _Intensity * edge * lengthFade * grain);
            }
            ENDHLSL
        }
    }
}
