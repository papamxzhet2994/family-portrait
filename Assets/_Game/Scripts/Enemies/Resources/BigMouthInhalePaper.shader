Shader "FamilyPortrait/Big Mouth Inhale Paper"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "WornPages"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 paper : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.paper = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            float PageHash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.paper.xy;
                float kind = input.paper.z;
                float seed = input.paper.w;
                float edge = min(min(uv.x, 1 - uv.x), min(uv.y, 1 - uv.y));
                float coarse = PageHash(floor(uv * float2(23.0, 29.0)) + seed * 37.0);
                float fibre = PageHash(floor(uv * float2(150.0, 77.0)) + seed * 71.0);
                half age = (1 - smoothstep(.0, .13, edge + coarse * .025));
                half3 surface = input.color.rgb * lerp(.86h, 1.09h, fibre);
                surface = lerp(surface, surface * half3(.68h, .53h, .38h), age * .43h);
                surface *= lerp(.90h, 1.05h, coarse);
                float border = step(.085, uv.x) * step(uv.x, .92) * step(.10, uv.y) * step(uv.y, .90);
                float ruled = (1 - smoothstep(.024, .061, abs(frac(uv.y * 11.0 + seed) - .5))) * border;
                if (kind < .5)
                {
                    // School exercise paper, worn blue ruling and a faded red margin.
                    surface = lerp(surface, half3(.27h, .35h, .40h), ruled * .32h);
                    float margin = (1 - smoothstep(.004, .017, abs(uv.x - .20))) * step(.06, uv.y) * step(uv.y, .94);
                    surface = lerp(surface, half3(.56h, .30h, .25h), margin * .32h);
                }
                else if (kind < 2.5)
                {
                    // Abandoned letter / small newspaper offcut. No actual text,
                    // just uneven banks of ink and fine broken strokes surviving wear.
                    float y = uv.y * (kind < 1.5 ? 13.0 : 19.0);
                    float row = floor(y + seed * 2.0);
                    float end = lerp(.63, .92, PageHash(float2(row, seed * 17.0)));
                    float lines = (1 - smoothstep(.04, .20, abs(frac(y + seed * 2.0) - .5))) *
                        border * step(uv.x, end) * step(.28, PageHash(float2(floor(uv.x * 43.0), row + seed * 11.0)));
                    surface = lerp(surface, half3(.22h, .20h, .18h), lines * .39h);
                    if (kind > 1.5)
                    {
                        float column = 1 - smoothstep(.004, .03, abs(uv.x - .49));
                        surface = lerp(surface, input.color.rgb, column * .70h);
                    }
                }
                else
                {
                    // A stiff browned card, with a damp stain on one torn corner.
                    float mark = distance(uv, float2(.19 + seed * .60, .12));
                    surface *= lerp(.74h, 1.0h, smoothstep(.05, .40, mark));
                }

                // Both faces receive restrained lighting so a bending leaf has a
                // changing value and real thickness of silhouette in an oblique view.
                half3 normal = normalize(input.normalWS + half3(.00001h, .00001h, .00001h));
                half3 eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                normal *= dot(normal, eye) < 0 ? -1 : 1;
                Light keyLight = GetMainLight();
                half direct = saturate(dot(normal, keyLight.direction));
                half fill = saturate(dot(normal, normalize(half3(.25h, .88h, -.40h))));
                half3 ambient = max(SampleSH(normal), half3(.23h, .22h, .20h));
                half3 lit = surface * (ambient * .74h + keyLight.color * direct * .47h + .16h + .19h * fill);
                return half4(MixFog(lit, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
