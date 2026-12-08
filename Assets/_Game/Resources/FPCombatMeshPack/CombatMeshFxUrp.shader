Shader "FamilyPortrait/Combat Mesh FX"
{
    Properties
    {
        [HDR] _Ink ("Ink and opacity", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Name "CombatMesh"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half value : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.value = max(.60h, v.color.r);
                return o;
            }

            half4 Frag(Varyings f) : SV_Target
            {
                half3 n = normalize(f.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(f.world);
                half rim = 1.0h - saturate(dot(n, view));
                rim *= rim;
                half top = saturate(dot(n, half3(.39h, .81h, -.43h)));
                half stripe = frac(f.world.y * 13.0 + f.world.x * .52 + f.world.z * .37);
                half stripeShade = lerp(.69h, 1.0h, smoothstep(.16h, .74h, stripe));
                half3 body = _Ink.rgb * f.value * (.31h + .89h * top) * stripeShade;
                half3 edge = lerp(_Ink.rgb, half3(1.0h, .93h, .86h), .57h) * rim * 1.12h;
                half solid = saturate(_Ink.a * (.69h + .17h * top));
                return half4(body * solid + edge * _Ink.a, solid);
            }
            ENDHLSL
        }
    }
}
