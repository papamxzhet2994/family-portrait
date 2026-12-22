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
            half4 Fragment(Varyings i) : SV_Target
            {
                float3 p = i.world;
                float grain = sin(dot(p,float3(41,32,-27))) * sin(dot(p,float3(19,-44,37)));
                float ripple = sin(p.x*24+sin(p.z*18))*sin(p.z*17+p.y*22);
                float3 n = normalize(i.normal + float3(grain,.02,ripple)*.055);
                float3 key = normalize(float3(-.48,.81,.38));
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                float light = .28+.66*saturate(dot(n,key));
                float spec = pow(saturate(dot(n,normalize(key+view))),42)*i.color.a;
                float sheen = pow(saturate(dot(n,normalize(float3(.14,1,.12)))),110)*i.color.a;
                return half4(i.color.rgb*(light+.065*grain)+float3(.24,.19,.15)*spec+
                    float3(.085,.069,.056)*sheen*(.6+.4*ripple),1);
            }
            ENDHLSL
        }
    }
}
