Shader "FamilyPortrait/CombatPressure"
{
    Properties
    {
        _DistortionStrength ("Refraction strength", Range(0, 1.5)) = 1
        _SpectralSeparation ("Overload color separation", Range(0, 1.5)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }

        Pass
        {
            Name "AirPressure"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _DistortionStrength;
                float _SpectralSeparation;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                // XYZ is the local displacement. W spans 1..2 across a lens, negative for overload.
                float4 pressure : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 pressure : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                // Crest UVs use the gap between plain ink (0) and lenses (±1..2).
                if (input.pressure.w == .25)
                {
                    output.pressure = float3(input.pressure.xy, 3.0 + input.pressure.z);
                    return output;
                }
                float4 shifted = TransformObjectToHClip(input.positionOS + input.pressure.xyz);
                float2 offset = shifted.xy / shifted.w - output.positionCS.xy / output.positionCS.w;
                output.pressure = float3(offset * float2(.5, -.5 * _ProjectionParams.x), input.pressure.w);
                return output;
            }

            float Grain(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031, .11369, .13787));
                q += dot(q, q.yzx + 19.19);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Grain(i), Grain(i + float2(1, 0)), f.x),
                            lerp(Grain(i + float2(0, 1)), Grain(i + 1), f.x), f.y);
            }

            half4 Breath(float2 uv, float age, half4 ink)
            {
                // Stretch the grain along the flow. A narrow continuous highlight
                // holds the silhouette while the trailing air tears into wisps.
                float2 p = float2(uv.x * 17.0, uv.y * 3.0 - age * 5.0);
                p.x += 1.2 * sin(p.x * .7 + uv.y * 3.0 + age * 3.0);
                float eddy = Noise(p);
                float grain = Noise(p * float2(3.7, 2.4) + eddy * 1.8);
                float d = uv.y - .45 + .075 * (eddy - .5) + .022 * (grain - .5);
                float ridge = 1.0 - smoothstep(.007, .038 + fwidth(d), abs(d));
                float strands = smoothstep(.31, .75, .52 * eddy + .48 * grain);
                ink.a *= .13 + .60 * strands + (.74 - .35 * strands) * ridge;
                ink.rgb = lerp(ink.rgb, half3(1, .97, .87), .26 * ridge);
                return ink;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.pressure.z >= 3.0)
                    return Breath(input.pressure.xy, input.pressure.z - 3.0, input.color);
                if (abs(input.pressure.z) < .5)
                    return input.color;

                float band = abs(input.pressure.z) - 1.0;
                half envelope = sin(PI * band);
                float2 offset = input.pressure.xy * _DistortionStrength;
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS) + offset * (envelope * (1.0 - 2.0 * band));
                half3 backdrop = SampleSceneColor(uv);
                if (input.pressure.z < 0.0)
                {
                    float2 separation = offset * (_SpectralSeparation * envelope);
                    backdrop.r = SampleSceneColor(uv + separation * .13).r;
                    backdrop.b = SampleSceneColor(uv - separation * .16).b;
                }
                return half4(lerp(backdrop, input.color.rgb, .12), input.color.a * envelope);
            }
            ENDHLSL
        }
    }
}
