Shader "FamilyPortrait/Dust In Light"
{
    Properties { _Window ("Рама", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Window);
            SAMPLER(sampler_Window);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _Projector;
                float4 _Air;
                float4 _LampA, _LampB;
                half4 _LampColorA, _LampColorB;
                half4 _NightTint;
            CBUFFER_END
            half3 LampScatter(float3 world, float4 lamp, half3 tint)
            {
                float3 d = world - lamp.xyz;
                return tint * (lamp.w * exp2(-dot(d,d)*.78));
            }
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 color : COLOR; };
            Varyings Vert(float3 p : POSITION, float4 data : TEXCOORD0)
            {
                Varyings o;
                float t = data.z + _Air.x*(.29+data.w*.27);
                p += float3(.28*sin(t),.27*sin(t*1.14),.15*cos(t*1.39));
                float3 world = TransformObjectToWorld(p);
                float3 beam = mul(_Projector,float4(world,1)).xyz;
                float shine = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,beam.xy/max(.05,beam.z)+.5,2).r;
                float warmth = saturate(1-length(p-float3(6,2.1,4.2))*.29);
                half3 scatter = float3(.58,.8,1)*shine*_Air.w + float3(1,.52,.19)*warmth;
                if (_NightTint.a > 0)
                {
                    scatter = sqrt(_NightTint.rgb)*shine*_Air.w*saturate(beam.z);
                    scatter += LampScatter(world,_LampA,_LampColorA.rgb);
                    scatter += LampScatter(world,_LampB,_LampColorB.rgb);
                }
                o.color = scatter * (.10+.43*data.w)*_Air.z*(.6+.34*sin(t*3));
                float3 eye = TransformWorldToView(world);
                o.uv=data.xy;
                // Keep foreground dust away from eyes and subtitles on portrait lenses.
                if (unity_OrthoParams.w < .5)
                {
                    o.color *= smoothstep(.62,1.52,-eye.z);
                    data.xy *= .38;
                }
                eye.xy += data.xy*(.007+.015*data.w);
                o.pos = mul(UNITY_MATRIX_P,float4(eye,1));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float v=saturate(1-dot(i.uv,i.uv));
                return half4(i.color*v*v,0);
            }
            ENDHLSL
        }
    }
}
