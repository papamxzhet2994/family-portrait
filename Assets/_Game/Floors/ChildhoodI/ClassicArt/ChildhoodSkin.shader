Shader "FamilyPortrait/Childhood Skin"
{
    Properties
    {
        [MainTexture] _BaseMap("Skin", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Relief", Range(0,2)) = .67
        _Smoothness("Smoothness", Range(0,1)) = .18
        _Metallic("Metallic", Range(0,1)) = 0
        [NoScaleOffset] _EmissionMap("Windup mask", 2D) = "white" {}
        [HDR] _EmissionColor("Rest light", Color) = (0,0,0,1)
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "WornSkin"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment Skin
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 Skin(Varyings input) : SV_Target
            {
                half4 result;
                LitPassFragment(input, result);
                // A broad cool bounce on the far shoulder, strongest at grazing angles.
                // Keep the centre of the face and the cavities in the room's own light.
                half3 n = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 right = normalize(cross(half3(0,1,0), view) + half3(.0001,0,0));
                half grazing = 1 - saturate(dot(n,view));
                half side = saturate(dot(n, right * .74h + half3(0,.60h,0)) + .16h);
                half3 dye = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 bounce = (.021h + .16h * sqrt(saturate(dye))) * half3(.63h,.79h,.88h);
                result.rgb += bounce * side * (.14h + grazing*grazing);
                return result;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
