Shader "FamilyPortrait/Psyche/Keepsake"
{
    Properties
    {
        _Warm ("Lamp warmth", Range(0,1)) = .55
        _Glow ("Lamp power", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Worn cloth and Bakelite"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Warm, _Glow;
            CBUFFER_END

            // Patina.rgb carries sRGB pigments with local occlusion from Blender.
            // Alpha selects woven wool, wood, lacquer, metal or lit glass.
            struct Surface
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 pigment : COLOR;
            };
            struct Shaded
            {
                float4 clip : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 view : TEXCOORD2;
                half4 pigment : COLOR;
                half fog : TEXCOORD3;
            };

            Shaded Vert(Surface v)
            {
                Shaded o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.vertex.xyz);
                o.clip = pos.positionCS;
                o.view = GetWorldSpaceNormalizeViewDir(pos.positionWS);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.local = v.vertex.xyz;
                o.pigment = v.pigment;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half Flake(float3 p)
            {
                float3 q = frac(floor(p) * float3(.1031, .11369, .13787));
                q += dot(q, q.yzx + 31.32);
                return frac((q.x + q.y) * q.z);
            }

            half4 Frag(Shaded i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                if (dot(n,v)<0) n = -n;
                half finish = i.pigment.a;
                half3 paint = SRGBToLinear(i.pigment.rgb);
                half3 key = normalize(half3(-.39,.82,-.38));
                half3 back = normalize(half3(.5,.32,.71));
                half3 ambient = lerp(half3(.29,.39,.52), half3(.44,.33,.26), _Warm);
                half3 light = lerp(half3(.79,.85,1), half3(1,.79,.53), _Warm);
                half3 rim = lerp(half3(1,.18,.07), half3(1,.46,.15), _Warm);
                half side = saturate(dot(n,back));
                half lit = saturate(dot(n,key));
                half occ = saturate(.25+i.local.y*1.1 + .43*n.y);
                half gloss = smoothstep(.34,.72,finish);
                half facing = saturate(dot(n,v));
                half spec = pow(saturate(dot(normalize(key+v),n)),lerp(11,54,gloss));
                half sheen = (1-facing)*(1-facing);
                half grit = Flake(i.local * 132.0);
                half wear = Flake(i.local * float3(12,21,53));
                half fiber = Flake(i.local * float3(57,80,10));
                half weather = .89 + .12*grit + .05*wear;
                if (finish < .18)
                {
                    float2 tex = float2(i.local.x + .14*i.local.z,i.local.z + i.local.y);
                    float fade = 1-saturate(max(fwidth(tex.x),fwidth(tex.y))*39);
                    weather *= .955 + .09*fiber + .09*fade*sin(tex.x*339)*cos(tex.y*308);
                }
                else if (finish < .37)
                    weather *= .897 + .18*fiber + .108*wear;
                else
                    weather += step(.965, grit)*step(.81,wear)*.28;
                half3 rgb = paint * weather * (ambient*(.5+.45*occ) + light*lit*(.64+.24*_Glow)
                    + rim*side*side*(.21+.53*_Glow));
                rgb += light*(spec * (.034+.34*gloss) + sheen*(.027+.08*gloss));
                rgb += rim * sheen * side * .17;
                if (finish > .84)
                    rgb = paint*(.53 + 1.76*_Glow) + .17*spec;
                #ifdef UNITY_COLORSPACE_GAMMA
                rgb = LinearToSRGB(rgb);
                #endif
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
