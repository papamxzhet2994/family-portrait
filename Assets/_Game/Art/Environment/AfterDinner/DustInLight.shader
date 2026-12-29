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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Window);
            SAMPLER(sampler_Window);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _Projector;
                float4 _Air;
                float4 _AirFlow;
                float4 _PhysicalWindow;
                float4 _LampA, _LampB;
                half4 _LampColorA, _LampColorB;
                half4 _NightTint;
            CBUFFER_END
            half3 LampScatter(float3 world, float4 lamp, half3 tint)
            {
                float3 d = world - lamp.xyz;
                return tint * (lamp.w * exp2(-dot(d,d)*.78));
            }
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 color : COLOR; float depth : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float4 data : TEXCOORD0)
            {
                Varyings o;
                float t = data.z + _Air.x*(.29+data.w*.27);
                // Stable particle identities live in the mesh. The GPU evaluates a
                // reversible trajectory so pausing and seeking the film stay exact.
                float draft = sin(dot(p.xz,float2(.67,.45)) + _Air.x*.22);
                p += float3(.28*sin(t),.27*sin(t*1.14),.15*cos(t*1.39));
                p += _AirFlow.x * draft * float3(.37,.13,.21);
                float3 world = TransformObjectToWorld(p);
                float3 beam = mul(_Projector,float4(world,1)).xyz;
                float2 lens = beam.xy/max(.05,beam.z+_PhysicalWindow.x);
                float shine = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,lens+.5,2).r;
                shine *= saturate((.25-dot(lens,lens))*20)*saturate(beam.z)*saturate((_AirFlow.y-beam.z)*.65)*_AirFlow.w;
                float warmth = saturate(1-length(p-float3(6,2.1,4.2))*.29);
                half3 scatter = float3(.58,.8,1)*shine*_Air.w + float3(1,.52,.19)*warmth;
                if (_NightTint.a > 0)
                {
                    scatter = sqrt(_NightTint.rgb)*shine*_Air.w;
                    scatter += LampScatter(world,_LampA,_LampColorA.rgb);
                    scatter += LampScatter(world,_LampB,_LampColorB.rgb);
                }
                o.color = scatter * (.10+.43*data.w)*_Air.z*(.72+.24*sin(t*1.7));
                float3 eye = TransformWorldToView(world);
                o.depth = -eye.z;
                o.uv=data.xy;
                // Keep foreground dust away from eyes and subtitles on portrait lenses.
                if (unity_OrthoParams.w < .5)
                {
                    o.color *= smoothstep(.62,1.52,-eye.z);
                    data.xy *= .38;
                }
                float sn,cs;
                sincos(t*.65,sn,cs);
                data.x *= lerp(.38,1,smoothstep(.03,.54,data.w));
                eye.xy += mul(float2x2(cs,-sn,sn,cs),data.xy)*(.007+.015*data.w);
                o.pos = mul(UNITY_MATRIX_P,float4(eye,1));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float v=saturate(1-dot(i.uv,i.uv));
                float fade = 1;
                if (_AirFlow.z > 0)
                {
                    float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
                    float scene = unity_OrthoParams.w > .5 ? LinearDepthToEyeDepth(raw) : LinearEyeDepth(raw,_ZBufferParams);
                    fade = saturate((scene-i.depth)*14);
                }
                return half4(i.color*v*v*fade,0);
            }
            ENDHLSL
        }
    }
}
