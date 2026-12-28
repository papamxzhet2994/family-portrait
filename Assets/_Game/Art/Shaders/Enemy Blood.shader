Shader "Family Portrait/Enemy Blood"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Fragment
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 tread : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 tread : TEXCOORD2;
                half4 color : COLOR;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS,false);
                o.color = v.color;
                o.tread = v.tread;
                return o;
            }
            float Hash(float3 v)
            {
                v = frac(v*.1031); v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float Grain(float3 p)
            {
                float3 cell=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                float a=lerp(Hash(cell),Hash(cell+float3(1,0,0)),t.x);
                float b=lerp(Hash(cell+float3(0,1,0)),Hash(cell+float3(1,1,0)),t.x);
                float c=lerp(Hash(cell+float3(0,0,1)),Hash(cell+float3(1,0,1)),t.x);
                float d=lerp(Hash(cell+float3(0,1,1)),Hash(cell+float3(1,1,1)),t.x);
                return lerp(lerp(a,b,t.y),lerp(c,d,t.y),t.z);
            }
            half3 Illuminate(Light source, half3 normal, half3 view, half3 dye, half gloss, half specular)
            {
                half facing = saturate(dot(normal,source.direction));
                half3 h = SafeNormalize(source.direction + view);
                half shine = pow(saturate(dot(normal,h)),lerp(16,144,gloss));
                half3 radiance = source.color * min(6,source.distanceAttenuation) * source.shadowAttenuation;
                return radiance * facing * (dye*.31 + specular*shine);
            }
            // Mirrored trainer sole. Rounded heel and toe, open instep, broken
            // herringbone ribs and a thin outside welt. The two ends dry independently.
            half Transfer(float4 tread, float3 world, float grain, float ripple, float marbling)
            {
                float pores = Grain(world*324)*2-1;
                float2 uv = tread.xy + float2(grain,ripple)*.036 + float2(pores,grain)*.014;
                float pressure = lerp(tread.z,tread.w,smoothstep(-.4,.15,uv.y));
                float2 heelUV = abs((uv-float2(.04,-.66))*float2(1.34,2.88));
                float heel = length(max(heelUV-.23,0))+.23;
                float toe = length((uv-float2(-.06,.40))*float2(1.04+.19*uv.y,1.68));
                float waist = length((uv-float2(.46,-.19))*float2(3.2,2.03));
                float outline = min(min(heel,toe),waist);
                outline -= .24 * saturate(1-abs(outline-waist)*2) * saturate(1-abs(heel-toe));
                float x = abs(uv.x+.045);
                float row = uv.y*7.9 + x*(uv.y < -.24 ? -.91 : 1.17);
                float groove = abs(frac(row)-.5);
                float aa = clamp(fwidth(row)*.3,.025,.22);
                float ribs = smoothstep(.16-aa,.16+aa,groove);
                ribs *= smoothstep(.026,.085,x);
                float rim = smoothstep(.82,.9,outline);
                float pattern = lerp(ribs,rim,smoothstep(.70,.82,outline));
                float fleck = .42*grain + .24*ripple + .62*(marbling-.5) + .28*pores;
                float wear = smoothstep(-.14,.28,pressure*.71 + fleck - .29);
                float contact = 1-smoothstep(.94,1.04,outline-.086*grain-.024*pores);
                float ink = contact * lerp(saturate(.06+.31*pressure+.41*fleck),1,pattern) * wear;
                // Small beads break away from the loaded toe and outside edge.
                float2 grid = world.xz*48;
                float seed = Hash(float3(floor(grid),3.7));
                float2 bead = frac(grid)-.5 + float2(frac(seed*51),frac(seed*84))*.4-.2;
                float spray = (1-smoothstep(.08,.14,length(bead)*(.6+seed)));
                spray *= step(seed,.23) * saturate(3.8-2.6*outline) * pressure;
                float smear = smoothstep(.32,.68,fleck) * saturate(4.5-3.68*outline) * pressure;
                return saturate(ink + spray + smear) * saturate(pressure*1.94);
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                if (i.color.a < 0) return half4(.006,.002,.003,-i.color.a);
                float3 p = i.world;
                bool print = i.color.a > 3.5;
                bool film = !print && i.color.a > 1.5;
                half depth = saturate(i.color.a - 2);
                half gloss = film ? .96 : saturate(i.color.a);
                float grain = Grain(p*73)*2-1;
                float ripple = Grain(p*11+grain*.13)*2-1;
                float marbling = Grain(p*float3(27,16,39)+float3(ripple,grain,ripple)*.51);
                half opacity = 1;
                if (print)
                {
                    opacity = Transfer(i.tread,p,grain,ripple,marbling);
                    clip(opacity-.045);
                    gloss = .42 + .37*opacity;
                }
                half3 view = GetWorldSpaceNormalizeViewDir(p);
                half3 n = SafeNormalize(i.normal + float3(grain,.018,ripple)*(film ? .091 : .105));
                if (dot(n,view)<0) n=-n;
                half3 dye = i.color.rgb * (.80 + .32*marbling + .12*grain + .22*ripple);
                half specular = gloss*gloss*.85;
                if (film)
                {
                    // Irregular drying line, dark centre and a thin reflective meniscus.
                    clip(depth + .21*ripple + .085*grain - .073);
                    half rim = 1-smoothstep(.12,.48,depth);
                    n = normalize(half3(n.x,abs(n.y),n.z) + half3(ripple,0,grain)*rim*.31);
                    specular = .022 + .74*rim + .58*smoothstep(.68,.86,marbling+.1*ripple);
                    dye *= .71+.36*smoothstep(.2,.8,depth);
                }
                half3 result = dye * (.17 + .13*saturate(n.y));
                result += Illuminate(GetMainLight(),n,view,dye,gloss,specular);
                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light source = GetAdditionalLight(lightIndex,p,half4(1,1,1,1));
                    #ifdef _LIGHT_LAYERS
                    if (IsMatchingLightLayer(source.layerMask, GetMeshRenderingLayer()))
                    #endif
                        result += Illuminate(source,n,view,dye,gloss,specular);
                LIGHT_LOOP_END
                half grazing = 1-saturate(dot(n,view));
                half3 sky = half3(.44,.67,.95)*specular;
                result += sky * (.14*grazing*grazing + .054*smoothstep(.57,.84,marbling)*saturate(n.y));
                if (print) result = result*.78 + dye*.105;
                return half4(result,opacity);
            }
            ENDHLSL
        }
    }
}
