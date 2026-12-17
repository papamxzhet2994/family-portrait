Shader "FamilyPortrait/Big Mouth Enamel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Enamel"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Vertex
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 dye : COLOR;
            };
            struct Fragment
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 dye : COLOR;
            };

            Fragment Vert(Vertex i)
            {
                Fragment o;
                o.world = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                o.dye = i.dye.rgb;
                return o;
            }

            half4 Frag(Fragment i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 key = normalize(float3(-.57, .81, -.35));
                float striation = i.uv.x * 32.0 + sin(i.uv.y * 11.0 + i.uv.x) * .75;
                float stain = .89 + .055 * sin(striation) + .035 * sin(striation * 3.2);
                float cavity = smoothstep(.72, .98, sin(striation * .34 + i.uv.y * 3.5))
                    * smoothstep(.3, .64, sin(striation * .9 - i.uv.y * 25.0));
                float diffuse = .13 + .75 * saturate(dot(key,n));
                float coat = pow(saturate(dot(n,normalize(key + v))), 38.0);
                float rim = pow(1.0 - saturate(dot(n,v)), 3.0);
                float3 enamel = i.dye * (diffuse * stain + .22 * rim);
                enamel *= lerp(float3(1,1,1), float3(.68,.42,.29), cavity * .72);
                enamel *= .38 + .62 * smoothstep(.07,.55,i.uv.y);
                enamel += (.28 + .24 * i.uv.y) * coat;
                return half4(enamel,1);
            }
            ENDHLSL
        }
    }
}
