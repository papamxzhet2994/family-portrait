Shader "FamilyPortrait/Receiver glass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Original screen", 2D) = "white" {}
        [HDR] _EmissionColor ("Phosphor", Color) = (.36,.51,.54,1)
        [HideInInspector] _ScreenOrigin ("Screen origin", Vector) = (0,0,0,0)
        [HideInInspector] _ScreenRight ("Screen right", Vector) = (1,0,0,0)
        [HideInInspector] _ScreenUp ("Screen up", Vector) = (0,1,0,0)
        [HideInInspector] _Tuning ("Time, load, collapse, flicker", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Phosphor"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ScreenOrigin, _ScreenRight, _ScreenUp, _Tuning;
                half4 _EmissionColor;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings
            {
                float4 position:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 world:TEXCOORD1;
                half3 normal:TEXCOORD2;
                half fog:TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                o.fog=ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i):SV_Target
            {
                float3 d=i.world-_ScreenOrigin.xyz;
                float2 p=float2(dot(d,_ScreenRight.xyz),dot(d,_ScreenUp.xyz));
                float time=_Tuning.x, load=_Tuning.y, off=_Tuning.z;
                half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 n=normalize(i.normal);
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half rim=pow(1-saturate(dot(n,eye)),3);
                half3 glass=paint*(.13h+.28h*SampleSH(n))+half3(.053h,.069h,.082h)*rim;
                // A separated shard has no live chassis coordinates.
                if (_ScreenOrigin.w<.5) return half4(MixFog(glass,i.fog),1);

                float2 curved=p*(1+.18*dot(p,p));
                float y=curved.y+.012*sin(17*curved.x+time*5)*load;
                float band=abs(frac(y*.85-time*(.46+.38*load))-.5);
                float bar=1-smoothstep(.018,.12,band);
                float row=y*31;
                float lines=.93+.07*sin(row*6.283)*saturate(1-fwidth(row));
                float2 cell=floor(curved*float2(93,56));
                float noise=frac(52.982*frac(dot(cell,float2(.06711,.00584))+floor(time*13)*.173));
                float snow=(noise-.5)*(.16+.51*load)*_Tuning.w;
                float2 extent=lerp(float2(.55,.48),float2(.026,.017),
                    smoothstep(float2(.51,.12),float2(.82,.52),off.xx));
                float2 mask=1-smoothstep(extent,extent+float2(.046,.025),abs(curved));
                float gain=mask.x*mask.y*(1-smoothstep(.85,.99,off));
                half3 picture=paint*(.54h+.26h*load)+.20h+bar*(.11h+.23h*load)+snow;
                picture=lerp(picture,half3(1.7,1.93,2.1),smoothstep(.15,.55,off));
                return half4(MixFog(glass+max(picture,0)*lines*gain*_EmissionColor.rgb,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
