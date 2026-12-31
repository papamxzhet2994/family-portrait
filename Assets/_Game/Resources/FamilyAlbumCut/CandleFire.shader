Shader "FamilyPortrait/Album/CandleFire"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Breath;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 centre = TransformObjectToWorld(float3(0,0,0));
                float3 up = TransformObjectToWorldDir(float3(0,1,0));
                float3 right = normalize(cross(up,GetWorldSpaceViewDir(centre)));
                float scale = length(mul((float3x3)unity_ObjectToWorld,float3(0,1,0)));
                o.positionCS = TransformWorldToHClip(centre+scale*(up*positionOS.y+right*positionOS.x));
                o.uv = uv;
                return o;
            }

            // The dark vapour cone and the blue foot stay on the cotton.
            // Displace only the hot upper plume when air moves past the wick.
            half4 Frag(Varyings i) : SV_Target
            {
                float y = i.uv.y / _Breath.x;
                float h = saturate(y);
                float bend = h*h*_Breath.y + sin(h*5.6)*h*_Breath.z;
                float x = abs((i.uv.x-.5)*2-bend);
                float w = .60 * pow(max(.0001,1-h),1.04) * sqrt(saturate(1-exp(-10*h)));
                float aa = clamp(fwidth(x)+fwidth(y),.017,.14);
                float edge = 1-smoothstep(w-aa,w+aa,x);
                float heat = 1-smoothstep(w*.31-aa,w+.02,x);
                float hollow = (1-smoothstep(.04,.31,h))*(1-smoothstep(.04,.27,x));
                float foot = smoothstep(.098,.26,h);
                float fall = smoothstep(0,.044,h)*(1-smoothstep(.86,1,h));
                float3 rim = lerp(float3(.16,.42,1.35),float3(2.4,.40,.018),foot);
                float3 core = lerp(float3(.33,.68,1.56),float3(5.2,2.25,.42),foot);
                float3 flame = lerp(rim,core,heat)*edge*(1-.89*hollow)*fall;
                return half4(flame*_Breath.w,0);
            }
            ENDHLSL
        }
    }
}
