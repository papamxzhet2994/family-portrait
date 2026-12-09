Shader "FamilyPortrait/Stage04BossSkin"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Worn facets"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 raw : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                half3 key = normalize(half3(-0.49h, 0.79h, 0.46h));
                output.positionCS = pos.positionCS;
                output.raw = input.positionOS.xyz;
                output.color.rgb = input.color.rgb * (0.53h + 0.47h * saturate(dot(normal, key)));
                output.color.a = input.color.a;
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            float Cell(float3 input)
            {
                float3 p = frac(input * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Grain is locked to the bone-local surface. Broad worn cells, long fiber
                // flecks and small matte chips remain attached when the limbs swing.
                float3 boneLocalPosition = input.raw;
                float tile = Cell(floor(boneLocalPosition * 49.0));
                float lint = Cell(floor(boneLocalPosition * float3(60.0, 7.0, 39.0)));
                float wear = Cell(floor(boneLocalPosition * 14.0));
                half streak = 0.93h + 0.11h * lint + 0.06h * tile;
                half chip = lerp(1.0h, 0.82h + 0.19h * wear, step(0.82, wear) * step(0.75, tile));
                half value = lerp(1.0h, streak * chip, input.color.a);
                return half4(MixFog(input.color.rgb * value, input.fogFactor), 1.0h);
            }
            ENDHLSL
        }
    }
}
