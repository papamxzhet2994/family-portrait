Shader "FamilyPortrait/School/Duty Pupil"
{
    Properties
    {
        [MainColor] _BaseColor("Fabric and skin", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Rest light", Color) = (0,0,0,1)
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("Depth", Float) = 1
        [HideInInspector] _Surface("Surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "School uniform"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UniformVertex
            #pragma fragment UniformFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Vertex
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 pigment : COLOR;
            };
            struct Interpolants
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 lightFog : TEXCOORD2;
                half4 pigment : COLOR;
            };
            Interpolants UniformVertex(Vertex v)
            {
                Interpolants o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.lightFog = half4(VertexLighting(o.positionWS, o.normalWS), ComputeFogFactor(pos.positionCS.z));
                o.pigment = v.pigment;
                return o;
            }
            half4 UniformFragment(Interpolants i) : SV_Target
            {
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = normalize(i.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1,1,1,1);
                inputData.vertexLighting = i.lightFog.xyz;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                SurfaceData surface = (SurfaceData)0;
                // The exported RGB is linear. Gloss stays independent of the hit flash.
                surface.albedo = i.pigment.rgb * _BaseColor.rgb;
                surface.smoothness = i.pigment.a;
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.emission = surface.albedo * _EmissionColor.rgb;
                half4 c = UniversalFragmentPBR(inputData, surface);
                half grazing = 1 - saturate(dot(inputData.normalWS,inputData.viewDirectionWS));
                c.rgb += grazing*grazing*grazing * half3(.018,.024,.027);
                c.rgb = MixFog(c.rgb,i.lightFog.w);
                return c;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
