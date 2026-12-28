Shader "FamilyPortrait/Threshold Depth"
{
    Properties
    {
        [MainTexture] _BaseMap("Base map", 2D) = "white" {}
        [MainColor] _BaseColor("Passage darkness", Color) = (.0745,.0941,.08235,1)
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Pass
        {
            Name "ThresholdDepth"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff, _Cull, _Surface;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalOS : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalOS = v.normalOS;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // Screen-space, antialiased seams in the virtual floor, not actual geometry.
            float Seam(float a, float step)
            {
                float distanceToJoint = abs(frac(a/step+.5)-.5)*step;
                return 1-smoothstep(.005,.013+min(fwidth(a),.045),distanceToJoint);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 baseColor = _BaseColor.rgb;
                // The authored cube is an opaque stop. Keep the outside, sides,
                // and low camera-facing cutaway identical to the existing stop.
                float3x3 objectToWorld = (float3x3)GetObjectToWorldMatrix();
                float3 size = float3(length(mul(objectToWorld,float3(1,0,0))),
                                     length(mul(objectToWorld,float3(0,1,0))),
                                     length(mul(objectToWorld,float3(0,0,1))));
                if (size.y < 1.05 || i.normalOS.z > -.9)
                    return half4(MixFog(baseColor,i.fog),1);

                // Cast an orthographic-aware camera ray beyond the front of the
                // backing in local metres. The real depth buffer, opaque mesh and
                // physics stop never move. The virtual space has no second door.
                float3 d = normalize(TransformWorldToObjectDir(-GetWorldSpaceViewDir(i.positionWS),false)*size);
                if (d.z < .06)
                    return half4(MixFog(baseColor,i.fog),1);

                float halfWidth = size.x*.5;
                float height = size.y;
                float3 p = float3(i.positionOS.x*size.x,(i.positionOS.y+.5)*height,0);
                const float rear = 2.45;
                float tx = abs(d.x)>.0001 ? ((d.x>0 ? halfWidth : -halfWidth)-p.x)/d.x : 999;
                float ty = abs(d.y)>.0001 ? ((d.y>0 ? height : 0)-p.y)/d.y : 999;
                float tz = rear/d.z;
                float dist = max(0,min(tz,min(tx,ty)));
                float3 hit = p + d*dist;
                bool floor = ty<=tx && ty<=tz && d.y<0;
                bool ceiling = ty<=tx && ty<=tz && d.y>0;
                bool farWall = tz<=tx && tz<=ty;

                // Imperfectly lit old flooring leads away from the aperture;
                // low painted skirting follows onto the back and side walls.
                float stain = .5+.5*sin(hit.z*7.1 + sin(hit.x*11.3));
                half3 color = baseColor*half3(.76,.80,.85);
                if (floor)
                {
                    float seam = max(Seam(hit.x,.37),Seam(hit.z,.47));
                    float bounce = exp2(-((hit.x+.43)*(hit.x+.43)*1.6 + (hit.z-.8)*(hit.z-.8)*.72));
                    color = baseColor * (.93 + .22*stain + .29*bounce - .29*seam);
                    color += half3(.012,.009,.005)*bounce;
                }
                else if (!ceiling)
                {
                    float skirting = 1-smoothstep(.105,.13,hit.y);
                    float band = 1-smoothstep(.70,.76,hit.y);
                    float ledge = smoothstep(.67,.69,hit.y)*(1-smoothstep(.72,.74,hit.y));
                    float dimLight = exp2(-((hit.y-1.42)*(hit.y-1.42)*2.1 + (hit.z-1.65)*(hit.z-1.65)*1.15));
                    color = baseColor*lerp(.83,1.20,dimLight)*lerp(1,.76,band);
                    color += half3(.004,.009,.011)*dimLight;
                    color *= 1-.34*skirting+.21*ledge;
                    if (farWall) color *= .80;
                }

                // Recessed edges and distance keep this subordinate to the
                // playable foreground, without adding any emissive light source.
                float mouth = smoothstep(.035,.25,dist);
                float attenuation = lerp(1,.65,saturate(hit.z/rear));
                half3 shaded = lerp(baseColor*.87,color*attenuation,mouth);
                return half4(MixFog(shaded,i.fog),1);
            }
            ENDHLSL
        }
        // Keep the original depth and depth-normal geometry for SSAO/camera depth.
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
    }
    FallBack "Universal Render Pipeline/Unlit"
}
