Shader "Family Portrait/Enemy Blood"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                return o;
            }
            float Hash(float3 v)
            {
                v = frac(v*.1031); v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float Grain(float3 p)
            {
                float3 cell=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                float a=lerp(Hash(cell),Hash(cell+float3(1,0,0)),t.x);
                float b=lerp(Hash(cell+float3(0,1,0)),Hash(cell+float3(1,1,0)),t.x);
                float c=lerp(Hash(cell+float3(0,0,1)),Hash(cell+float3(1,0,1)),t.x);
                float d=lerp(Hash(cell+float3(0,1,1)),Hash(cell+float3(1,1,1)),t.x);
                return lerp(lerp(a,b,t.y),lerp(c,d,t.y),t.z);
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                float3 p = i.world;
                float grain = Grain(p*61)*2-1;
                float ripple = Grain(p*14+grain*.14)*2-1;
                float marbling = Grain(p*23+float3(ripple,grain,0)*.32);
                float3 n = normalize(i.normal + float3(grain,.02,ripple)*.055);
                float3 key = normalize(float3(-.48,.81,.38));
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                float light = .26+.70*saturate(dot(n,key));
                float spec = pow(saturate(dot(n,normalize(key+view))),lerp(11,54,i.color.a))*i.color.a;
                float sheen = pow(saturate(dot(n,normalize(float3(.14,1,.12)))),110)*i.color.a;
                return half4(i.color.rgb*(light+.095*grain+.13*(marbling-.5))+float3(.30,.23,.18)*spec+
                    float3(.085,.069,.056)*sheen*saturate(.34+.68*marbling+.28*ripple),1);
            }
            ENDHLSL
        }
    }
}
