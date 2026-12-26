Shader "FamilyPortrait/MemoryProjectorScreen"
{
    Properties
    {
        _MainTex ("Memory image", 2D) = "white" {}
        _Glow ("Lamp intensity", Range(0,2)) = 1
        _ImageAspect ("Image aspect", Float) = 1.4545
        _ScreenAspect ("Screen aspect", Float) = 1.4545
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Name "Projected photograph"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Glow;
                float _ImageAspect;
                float _ScreenAspect;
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
                float2 uv = i.uv-.5;
                float ratio = max(.01, _ScreenAspect)/max(.01, _ImageAspect);
                uv *= float2(max(1,ratio),max(1,1/ratio));
                uv += .5;
                // When a square memory appears, keep its original proportions.
                half2 coverage = smoothstep(0,.012,uv)*smoothstep(0,.012,1-uv);
                half mask = coverage.x * coverage.y;
                half3 photo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv)).rgb;
                float2 offset = i.uv-.5;
                half falloff = exp2(-2.6*dot(offset,offset));
                half folds = 1 + .035*sin(i.uv.x*47+i.uv.y*2) + .024*cos(i.uv.x*83);
                half3 cloth = half3(.063,.047,.03);
                half3 light = half3(1,.79,.51) * falloff * folds;
                // Lift the dark pencil drawings like a backlit print, retaining ink blacks.
                half3 print = .06 + photo * 3.8;
                return half4(cloth + light * lerp(.1,print,mask) * _Glow,1);
            }
            ENDHLSL
        }
    }
}
