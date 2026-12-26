Shader "FamilyPortrait/UI/TornPaper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [Toggle] _Portrait ("Portrait atlas", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PORTRAIT_ON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            float Fibre(float y)
            {
                float2 p = floor(y) + float2(0,1);
                float2 n = frac(p * .1031);
                n *= n + 33.33;
                n *= n + n;
                n = frac(n);
                return lerp(n.x,n.y,frac(y)) - .5;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Both moving halves share the same tear and material. The
                // sign of the horizontal texture coordinate selects the half.
                float2 uv = abs(i.uv);
                half4 paint = tex2D(_MainTex, uv);
                #if defined(_PORTRAIT_ON)
                // Feather the charcoal haze at the boundary of each atlas cell.
                float2 cell = frac(uv * float2(3, 2));
                float2 margin = min(cell, 1-cell);
                paint.a *= smoothstep(.005, .04, min(margin.x, margin.y));
                paint.a *= smoothstep(.01, .13, cell.y);
                return paint * i.color;
                #else
                half3 ink = paint.rgb;
                float y = uv.y;
                float seam = .5 + .11*(y-.5) + .032*Fibre(y*9) +
                    .019*Fibre(y*31) + .011*Fibre(y*83) + .005*Fibre(y*314);
                float distance = (seam - uv.x) * (i.uv.x >= 0 ? 1 : -1);
                float feather = max(.0004, fwidth(uv.x));
                float edge = .003 + .004*Fibre(y*113) + .002*Fibre(y*413);
                float pulp = .48 + .25*Fibre(y*89) + .45*Fibre(y*391);
                half3 paper = half3(.91,.70,.44) * pulp;
                ink = lerp(paper, ink, smoothstep(edge-feather,edge+feather,distance));
                return half4(ink*i.color.rgb, i.color.a * saturate(1+distance/feather));
                #endif
            }
            ENDCG
        }
    }
}
