Shader "FamilyPortrait/Intro/Photographic Paper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photograph", 2D) = "white" {}
        _Paper ("Paper in room light", Color) = (.81,.76,.68,1)
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Stencil write mask", Float) = 255
        _StencilReadMask ("Stencil read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            half4 _Paper;

            struct Input
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            Varyings Vert(Input v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xy;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float Grain(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                // Both axes shrink by the same amount, preserving the original 16:9 exposure.
                float2 picture = (i.uv - float2(.042,.065)) / .916;
                float edge = min(min(picture.x, 1.0 - picture.x),
                                 min(picture.y, 1.0 - picture.y));
                float transition = max(fwidth(edge), .0005);
                half imageMask = smoothstep(-transition, transition, edge);
                half3 photo = tex2D(_MainTex, saturate(picture)).rgb;
                half gray = dot(photo, half3(.2126,.7152,.0722));
                half3 ink = lerp(photo, gray.xxx, .055) * half3(.97,.935,.88)
                          + half3(.013,.009,.005);

                float2 cell = i.uv * float2(780,438);
                half fibers = (Grain(floor(cell)) - .5) * .030;
                half tooth = (Grain(floor(i.uv * float2(164,90))) - .5) * .020;
                half paperFalloff = .90 + .10 * saturate(1.0 - length((i.uv - float2(.36,.78)) * float2(1.0,1.3)));
                half3 paper = _Paper.rgb * (paperFalloff + fibers + tooth);
                paper *= 1.0 - .20 * smoothstep(-.012, -.001, edge);
                ink *= .91 + .09 * smoothstep(0.0, .055, edge);
                half4 color = half4(lerp(paper, ink, imageMask), 1) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
