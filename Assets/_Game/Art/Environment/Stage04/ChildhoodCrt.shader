Shader "FamilyPortrait/Childhood CRT"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Output Vert(Input v)
            {
                Output o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float Mark(float2 p, float2 a, float2 b)
            {
                float2 d = b - a;
                float dst = length(p - a - saturate(dot(p - a, d) / dot(d, d)) * d);
                return 1.0 - smoothstep(.013, .029, dst);
            }

            half4 Frag(Output i) : SV_Target
            {
                float2 uv = i.uv;
                float rowIndex = floor(uv.y * 54.0);
                float crawl = sin(rowIndex * 39.17 + _Time.y * 4.1 + floor(uv.x * 72.0) * 11.7);
                float2 p = uv + float2(.006 * sin(rowIndex * .5 + _Time.y * 1.2), 0);
                float drawing = Mark(p, float2(.22,.51), float2(.47,.80))
                              + Mark(p, float2(.47,.80), float2(.77,.52))
                              + Mark(p, float2(.28,.55), float2(.30,.23))
                              + Mark(p, float2(.73,.55), float2(.71,.23))
                              + Mark(p, float2(.30,.23), float2(.71,.23))
                              + Mark(p, float2(.47,.25), float2(.46,.43))
                              + Mark(p, float2(.46,.43), float2(.57,.40))
                              + Mark(p, float2(.57,.40), float2(.58,.25));
                float roll = 1.0 - smoothstep(.01,.08,abs(uv.y-frac(_Time.y*.17)));
                float vignette = saturate(1.0 - .47 * dot(uv-.5,uv-.5) * 4.0);
                float scan = .87 + .13 * sin(uv.y * 220.0);
                float3 baseTone = float3(.08,.31,.34) * (1.0 + .11*crawl + .11*roll);
                return half4((baseTone + saturate(drawing)*float3(.64,.56,.27))*scan*vignette,1);
            }
            ENDHLSL
        }
    }
}