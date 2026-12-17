Shader "FamilyPortrait/Big Mouth Remains"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Vertex
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };
            struct Fragment
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                half3 dye : COLOR;
            };

            Fragment Vert(Vertex i)
            {
                Fragment o;
                o.world = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.dye = i.color.rgb;
                return o;
            }

            half4 Frag(Fragment i) : SV_Target
            {
                float3 p = i.world;
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                float2 curl = sin(p.xz * 6.7 + 2.1 * sin(p.zx * 4.3 + p.y));
                float threads = sin(p.x * 19 + 3 * curl.y) * sin(p.z * 13 + p.y * 22 + curl.x);
                float grain = sin(dot(p, float3(39, 27, -13)) + curl.x * 3) * sin(p.z * 37 + curl.y * 2);
                float3 n = normalize(i.normal + float3(threads, .02, grain) * .065);
                float3 key = normalize(float3(-.48, .81, .38));
                float light = .15 + .63 * saturate(dot(n,key));
                float wet = pow(saturate(dot(n,normalize(key + view))), 54);
                float glint = pow(saturate(dot(n,normalize(float3(.15,1,.12)))), 142) * saturate(curl.y - curl.x);
                float3 body = i.dye * (light + threads * .07 + grain * .04);
                body += float3(.46,.29,.26) * wet + float3(.096,.048,.037) * glint;
                return half4(body,1);
            }
            ENDHLSL
        }
    }
}
