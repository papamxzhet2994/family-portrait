Shader "FamilyPortrait/Attack fragments"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Fired clay and wire"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input { float4 position : POSITION; half4 color : COLOR; float4 surface : TEXCOORD0; };
            struct Output
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half4 pigment : COLOR;
                half fog : TEXCOORD1;
                half glow : TEXCOORD2;
            };

            Output Vert(Input v)
            {
                Output o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.pigment = v.color;
                o.glow = max(0,-v.surface.z);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half3 Illuminate(Light l, half3 n, half3 view, half3 color, half shine)
            {
                half cosine = saturate(dot(n,l.direction));
                half glint = pow(saturate(dot(n,SafeNormalize(view+l.direction))), 24.0h);
                return l.color * l.distanceAttenuation * (cosine*color + glint*shine*0.62h);
            }

            half4 Frag(Output i) : SV_Target
            {
                half3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                float3 face = cross(ddy(i.world),ddx(i.world));
                half3 n = face * rsqrt(max(dot(face,face),1e-22));
                n *= dot(n,eye) < 0 ? -1 : 1;
                half3 tint = i.pigment.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    tint = SRGBToLinear(tint);
                #endif
                half strength = saturate(i.pigment.a);
                half rim = pow(1-saturate(dot(n,eye)), 3.0h);
                half3 light = Illuminate(GetMainLight(),n,eye,tint,strength);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.world;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex, i.world);
                        #ifdef _LIGHT_LAYERS
                        if (IsMatchingLightLayer(lamp.layerMask, GetMeshRenderingLayer()))
                        #endif
                            light += Illuminate(lamp,n,eye,tint,strength);
                    LIGHT_LOOP_END
                #endif
                // Leave a low, steady edge even in rooms with no directional light.
                half3 body = tint * (0.14h + 0.23h*strength + SampleSH(n)*0.32h);
                body += min(light,1.14h) * 0.62h + tint*rim*(0.12h+0.27h*strength);
                body += tint*i.glow*strength;
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
        // Only solid props opt in to casting. The dynamic meshes have no vertex
        // normals, so use a depth-only silhouette with no normal displacement.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Depth
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Cast(float3 p : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(p);
            }
            half4 Depth() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
