Shader "FamilyPortrait/MemoryProjectorBeam"
{
    Properties
    {
        _Color ("Lamp colour", Color) = (1, 0.73, 0.38, 1)
        _Intensity ("Air glow", Range(0,2)) = 1
        _Age ("Elapsed seconds", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
        Pass
        {
            Name "Air"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4x4 _ObjectToBeam;
                half4 _Color;
                half _Intensity;
                float _Age;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 beam : TEXCOORD0;
                float3 direction : TEXCOORD1;
                float3 uvBand : TEXCOORD2;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                // The FBX packs the frustum, two halos and dust in separate UV bands.
                float band = floor(v.uv.x * .5 + .01);
                o.uvBand = float3(v.uv - float2(2*band+.5,.5),band);
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                if (band > 2.5 && band < 63.5)
                {
                    float phase = band * 2.4 + _Age * (.52 + frac(band*.317));
                    world.xy += float2(.032*sin(phase), .048*cos(phase*.81));
                }
                o.positionCS = TransformWorldToHClip(world);
                o.beam = mul(_ObjectToBeam, v.positionOS).xyz;
                float3 viewRay = -GetWorldSpaceNormalizeViewDir(world);
                o.direction = mul((float3x3)_ObjectToBeam, TransformWorldToObjectDir(viewRay, false));
                return o;
            }

            // Integrate light only inside the expanding rectangular cone. The
            // near face supplies the start, so adjacent faces never double-add.
            float Scatter(float3 start, float3 direction)
            {
                float stepSize = .152 * saturate(start.z + .16);
                float3 delta = direction * stepSize;
                float3 p = start + .5 * delta;
                float sum = 0;
                [unroll] for (int j=0; j<10; j++, p+=delta)
                {
                    float2 xy = p.xy / max(.035,p.z+.022);
                    float edge = max(abs(xy.x),abs(xy.y));
                    float density = (1-smoothstep(.52,1,edge)) * (1-smoothstep(.82,1,p.z));
                    density *= smoothstep(0,.045,p.z) / max(.06,p.z*p.z);
                    float shaft = .92 + .055*sin(xy.x*22) + .025*cos(xy.x*43+xy.y*9);
                    sum += density * shaft;
                }
                return sum * stepSize * .115;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r2 = dot(i.uvBand.xy,i.uvBand.xy)*4;
                float band = i.uvBand.z;
                if (band > 63.5) return half4(0,0,0,.63 * exp2(-4.2*r2) * saturate(1-r2));
                float glow;
                if (band < .5) glow = Scatter(i.beam, i.direction);
                else if (band < 1.5) glow = 2.1*exp2(-92*r2) + .48*exp2(-7*r2);
                else if (band < 2.5) glow = .135*exp2(-3.6*r2) * (1-smoothstep(.72,1,r2));
                else glow = exp2(-5*r2) * (.66+.32*sin(band*4.62+_Age*1.35));
                return half4(_Color.rgb * glow * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
