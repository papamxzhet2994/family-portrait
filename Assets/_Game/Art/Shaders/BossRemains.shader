Shader "FamilyPortrait/Boss remains"
{
    Properties
    {
        _Textile ("Cuddles textile atlas", 2D) = "white" {}
        [Normal] _Weave ("Cotton weave", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Worn surfaces"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Textile);
            SAMPLER(sampler_Textile);
            TEXTURE2D(_Weave);
            SAMPLER(sampler_Weave);

            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float4 surface : TEXCOORD0;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 surface : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.surface = v.surface.xyz;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half3 Shade(Light lamp, half3 n, half3 view, half3 dye, half gloss, half power)
            {
                half nl = saturate(dot(n,lamp.direction));
                half nh = saturate(dot(n,SafeNormalize(view+lamp.direction)));
                half spec = pow(nh,power)*gloss*nl;
                return lamp.color*min(5.5,lamp.distanceAttenuation)*lamp.shadowAttenuation*(nl*dye+spec);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float kind = i.surface.z;
                float2 uv = i.surface.xy;
                half3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                half3 n = SafeNormalize(i.normal);
                n *= dot(n,eye)<0 ? -1 : 1;
                half3 tint = i.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint = SRGBToLinear(tint);
                #endif
                half gloss = .13h, power = 28;
                half3 edge = tint*.06h;
                if (kind>.5 && kind<2.5)
                {
                    half3 cloth = SAMPLE_TEXTURE2D(_Textile,sampler_Textile,uv).rgb;
                    half3 yarn = UnpackNormal(SAMPLE_TEXTURE2D(_Weave,sampler_Weave,uv*1.6));
                    half3 x = SafeNormalize(cross(abs(n.y)>.93 ? half3(0,0,1) : half3(0,1,0),n));
                    n = SafeNormalize(n + (x*yarn.x+cross(n,x)*yarn.y)*.46h);
                    tint *= kind<1.5 ? cloth*1.42h : lerp(half3(1,1,1),cloth,.32h);
                    edge = tint*(kind<1.5 ? .32h : .64h);
                    gloss = .008h;
                }
                else if (kind>2.5 && kind<3.5)
                {
                    // Narrow wet highlights and a low, cool reflection on glancing surfaces.
                    gloss = .35h;
                    power = 94;
                    edge = half3(.073h,.061h,.051h);
                    tint *= .90h+.10h*sin(uv.y*13+uv.x*9);
                }
                else if (kind>5.5)
                {
                    half grain = sin(uv.x*47+3*sin(uv.y*5+uv.x*11));
                    tint *= .82h+.18h*grain;
                    gloss = .048h;
                }
                else if (kind>4.5)
                {
                    gloss = .63h;
                    power = 86;
                    edge = half3(.15h,.27h,.29h);
                    tint += half3(.024h,.056h,.062h)*saturate(uv.y);
                }
                else if (kind>3.5)
                {
                    half wear = sin(uv.x*32+sin(uv.y*12))*sin(uv.x*9+uv.y*7);
                    tint *= .88h+.12h*wear;
                    gloss = .072h;
                    power = 32;
                }
                half rim = pow(1-saturate(dot(n,eye)),3);
                gloss *= .28h+.72h*i.color.a;
                half3 light = Shade(GetMainLight(TransformWorldToShadowCoord(i.world)),n,eye,tint,gloss,power);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
                        light += Shade(lamp,n,eye,tint,gloss,power);
                    LIGHT_LOOP_END
                #endif
                half3 body = tint*(.17h+SampleSH(n)*.63h)+light*.72h+edge*rim;
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "FamilyPortrait/Attack fragments/SHADOWCASTER"
    }
}
