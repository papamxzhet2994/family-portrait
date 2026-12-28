Shader "FamilyPortrait/School Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Цвет", 2D) = "white" {}
        [MainColor] _BaseColor("Оттенок", Color) = (1,1,1,1)
        _MetallicGlossMap("Металл / окклюзия / высота / гладкость", 2D) = "white" {}
        _Smoothness("Гладкость", Range(0,1)) = 1
        _OcclusionStrength("Окклюзия", Range(0,1)) = 1
        _BumpScale("Высота рельефа, мм", Range(0,12)) = 3
        [HideInInspector] _BumpMap("Normal", 2D) = "bump" {}
        [HideInInspector] _OcclusionMap("AO", 2D) = "white" {}
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
        [HideInInspector] _Metallic("Metallic", Float) = 0
        [HideInInspector] _EmissionColor("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "SCHOOLFORWARD"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment SchoolFragment
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // Surface gradient in metres. Mirrored UVs and rotated furniture use
            // the actual pixel footprint without a baked tangent vertex stream.
            float3 Relief(float3 p, float3 normal, float height)
            {
                float3 n = normalize(normal);
                float3 dx = ddx(p), dy = ddy(p);
                float3 a = cross(dy,n), b = cross(n,dx);
                float det = dot(dx,a);
                float3 slope = (ddx(height)*a + ddy(height)*b)*sign(det)/max(1e-8,abs(det));
                // Limit steep slopes on tiny bevels and hardware.
                slope *= rsqrt(1 + 6*dot(slope,slope));
                return normalize(n-slope);
            }

            half4 SchoolFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 packed = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                SurfaceData surface = (SurfaceData)0;
                half3 authored = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb;
                // School native floor art occupies Y=0..0.055 in its mesh.
                // Soften the high-frequency albedo and normal relief only on
                // those nearly horizontal surfaces, leaving walls / furniture,
                // material hue, shading and painted court lines intact.
                float localHeight=TransformWorldToObject(input.positionWS).y;
                float floorMask=smoothstep(.91,.995,input.normalWS.y)*(1-smoothstep(.06,.12,abs(localHeight)));
                half3 broad = SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,input.uv,6).rgb;
                surface.albedo = lerp(authored,broad,floorMask*.32)*_BaseColor.rgb;
                surface.metallic = packed.r;
                surface.occlusion = lerp(1,packed.g,_OcclusionStrength);
                surface.smoothness = packed.a*_Smoothness;
                surface.alpha = 1;
                surface.normalTS = half3(0,0,1);
                input.normalWS = Relief(input.positionWS,input.normalWS,packed.b*(_BumpScale*.001)*lerp(1,.70,floorMask));
                InputData lighting;
                InitializeInputData(input,surface.normalTS,lighting);
                InitializeBakedGIData(input,lighting);
                half4 color = UniversalFragmentPBR(lighting,surface);
                return half4(MixFog(color.rgb,lighting.fogCoord),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
        UsePass "Universal Render Pipeline/Lit/META"
        UsePass "Universal Render Pipeline/Lit/MOTIONVECTORS"
    }
    FallBack "Universal Render Pipeline/Lit"
}
