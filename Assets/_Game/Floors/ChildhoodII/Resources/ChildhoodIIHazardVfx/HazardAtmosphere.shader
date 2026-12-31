Shader "FamilyPortrait/Childhood II hazard atmosphere"
{
    Properties
    {
        [HideInInspector] _VolumeMode ("Volume mode", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
        [HideInInspector] _CullMode ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Material and translucent air"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_DepthWrite]
            ZTest LEqual
            Cull [_CullMode]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _VolumeMode;
                float _SrcBlend;
                float _DstBlend;
                float _DepthWrite;
                float _CullMode;
            CBUFFER_END
            struct Input { float4 position:POSITION; half3 normal:NORMAL; float4 color:COLOR; float4 surface:TEXCOORD0; };
            struct Output
            {
                float4 position:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float4 surface:TEXCOORD2;
                float4 pigment:COLOR;
                half fog:TEXCOORD3;
            };
            Output Vert(Input v)
            {
                Output o;
                o.world=TransformObjectToWorld(v.position.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.surface=v.surface;
                o.pigment=v.color;
                o.fog=ComputeFogFactor(o.position.z);
                return o;
            }
            half3 Illuminate(Light l,half3 n,half3 view,half3 color,half shine,half power)
            {
                half cosine=saturate(dot(n,l.direction));
                half glint=pow(saturate(dot(n,SafeNormalize(view+l.direction))),power);
                return l.color*l.distanceAttenuation*(cosine*color+glint*shine);
            }
            half4 Frag(Output i):SV_Target
            {
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half3 tint=i.pigment.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    // Artist colors are authored in display space, as on existing FamilyAttack.
                    tint=SRGBToLinear(max(tint,0));
                #endif
                if(_VolumeMode>.5)
                {
                    half facing=saturate(dot(SafeNormalize(i.normal),eye));
                    half alpha=saturate(i.pigment.a);
                    float u=i.surface.x, v=i.surface.y, phase=i.surface.w;
                    if(i.surface.z<.5)
                    {
                        // Smooth projected optical thickness of a tube/ellipsoid:
                        // zero at the silhouette, concentrated warm or cold inner glow.
                        half thickness=pow(facing,1.6);
                        half intensity=alpha*thickness;
                        return half4(tint*intensity*2.1,intensity*.12);
                    }
                    if(i.surface.z<1.5)
                    {
                        // Curved volumetric interference crest. Chromatic ridges
                        // follow actual wave-space coordinates; never a decal.
                        half envelope=pow(saturate(facing),.65);
                        half ripple=.48+.52*pow(.5+.5*sin(u*28.0+v*15.0+phase*6.28+
                            sin(v*9.0-u*5.0)*1.3),5.0);
                        half intensity=alpha*envelope*ripple;
                        half3 spectral=lerp(tint,tint*half3(.72,1.14,1.27),.5+.5*sin(v*17.0+u*5.0));
                        return half4(spectral*intensity*1.72,intensity*.31);
                    }
                    // A cloud is true ellipsoidal geometry, soft-edged and
                    // premultiplied; no camera-facing smoke squares or PNGs.
                    half density=alpha*pow(facing,1.85);
                    half grain=.82+.12*sin(u*18.0+v*9.0+phase*3.0)+.06*sin(v*27.0-u*11.0);
                    density*=grain;
                    return half4(MixFog(tint,i.fog)*density,density);
                }
                float3 derivative=cross(ddy(i.world),ddx(i.world));
                half3 n=derivative*rsqrt(max(dot(derivative,derivative),1e-22));
                n*=dot(n,eye)<0?-1:1;
                half strength=saturate(i.pigment.a);
                half finish=i.surface.z;
                half shine=.26, power=22;
                if(finish>5.5)
                {
                    // Veneer/grain bands following the actual fragment UV.
                    float vein=i.surface.x*47.0+sin(i.surface.y*6.5)*1.65+
                        sin(i.surface.y*13.0+i.surface.x*7.0)*.44;
                    half pore=.75+.20*sin(vein)+.05*sin(vein*4.2);
                    tint*=.78+.30*pore;
                    shine=.19;power=16;
                }
                else if(finish>4.5)
                {
                    // Cold polished ceramic / thick broken glass with varied
                    // directional sheen. No fake humanoid reflection.
                    tint*=.92+.08*sin(i.surface.x*18.0+i.surface.y*5.0);
                    shine=.82;power=61;
                }
                half rim=pow(1-saturate(dot(n,eye)),3.0);
                half3 light=Illuminate(GetMainLight(),n,eye,tint,shine*strength,power);
                #if defined(_ADDITIONAL_LIGHTS)||defined(_ADDITIONAL_LIGHTS_VERTEX)
                    InputData inputData=(InputData)0;
                    inputData.positionWS=i.world;
                    inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.position);
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp=GetAdditionalLight(lightIndex,i.world);
                        #ifdef _LIGHT_LAYERS
                        if(IsMatchingLightLayer(lamp.layerMask,GetMeshRenderingLayer()))
                        #endif
                            light+=Illuminate(lamp,n,eye,tint,shine*strength,power);
                    LIGHT_LOOP_END
                #endif
                half3 body=tint*(.17+.22*strength+SampleSH(n)*.33);
                body+=min(light,1.20)*.59+tint*rim*(.10+.29*strength);
                body+=tint*max(0,-finish)*strength;
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
    }
}