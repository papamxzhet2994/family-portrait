Shader "FamilyPortrait/Room Floor History"
{
    SubShader
    {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "FLOORHISTORY"
            Cull Off ZTest LEqual ZWrite Off
            Blend Zero SrcColor ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos);
                o.uv = v.uv;
                o.data = v.data;
                return o;
            }

            // Faded dry shoe tread, never a wet red silhouette: separate heel
            // and toe pods with irregular missing chevrons and a narrow waist.
            float Shoe(float2 p, float seed)
            {
                p.x += .07*sin(p.y*2.7+seed*3.1);
                float2 toe = (p-float2(.03,.36))/float2(.80,.59);
                float2 heel = (p-float2(-.07,-.56))/float2(.60,.38);
                float toeShape=1-smoothstep(.70,1.02,dot(toe,toe));
                float heelShape=1-smoothstep(.68,1.02,dot(heel,heel));
                float tread=1-smoothstep(.15,.43,abs(frac(p.y*5.2+abs(p.x)*1.5+seed*.6)-.5));
                float broken=.62+.38*sin(p.y*11.1+p.x*8.9+seed*7.0);
                return max(toeShape,heelShape*.77)*(.20+.80*tread)*broken;
            }

            // Two parallel dragged chair or cabinet-leg tracks, hairline
            // parallel abrasions, and no dark rectangular base behind them.
            float Drag(float2 p,float seed)
            {
                float wobble=.08*sin(p.y*3.7+seed*8);
                float a=abs(p.x-.41-wobble);
                float b=abs(p.x+.41+wobble*.64);
                float scratches=max(exp2(-a*a*290),.82*exp2(-b*b*245));
                float feather=.31*exp2(-a*a*49)+.23*exp2(-b*b*55);
                float wear=.46+.54*smoothstep(-.45,.75,sin(p.y*17+seed*9+p.x*4.4));
                return saturate((scratches+feather)*wear)*(1-smoothstep(.66,1,abs(p.y)));
            }

            // A diffuse non-circular, torn cleaning streak. The strongest
            // traces make direction visible while the irregular edge fades out.
            float Mop(float2 p,float seed)
            {
                float stagger=.17*sin(p.y*3.2+seed*8)+.06*sin(p.y*11+seed*17);
                float2 q=float2(p.x+stagger,p.y);
                float shape=1-smoothstep(.32,1.0,dot(q*q,q*q));
                float wipe=.29+.71*smoothstep(-.4,.74,sin(q.x*19+q.y*2.5+seed*13));
                float broken=.62+.38*sin(p.y*6.8+p.x*3.2+seed*5.6);
                return saturate(shape*wipe*broken);
            }

            // Rust and dust caught just under an actual radiator, warmer at the
            // wall and thinner in the direction a drop or mop would spread.
            float Radiator(float2 p,float seed)
            {
                float t=saturate(p.y*.5+.5);
                float pool=1-smoothstep(.40,1.0,abs(p.x));
                float d=abs(p.x-.42-.07*sin(p.y*6));
                float r=abs(p.x+.34-.07*sin(p.y*5.4+seed));
                float central=abs(p.x+.05+.06*sin(p.y*3.5+seed*6));
                float lines=.55*exp2(-d*d*96)+.60*exp2(-r*r*116)+.35*exp2(-central*central*112);
                return saturate(pool*(.45*exp2(-t*5.1)+lines*(1-t)*(.53+.47*sin(p.y*12+seed*11))));
            }

            // Broad dry abrasion/dust near furniture. Uneven lobes with soft
            // broken contours, no dark puddle boundary or repeating noise tile.
            float SettledWear(float2 p,float seed)
            {
                float angle=seed*6.2831853;
                float2 q=p+float2(.13*sin(p.y*4.1+angle),.11*sin(p.x*3.1-angle));
                float lobe=1-smoothstep(.22,1.00,dot(q/float2(.92,.79),q/float2(.92,.79)));
                float2 t=(p+float2(.31,-.23))/float2(.62,.54);
                float secondary=.68*(1-smoothstep(.17,1.00,dot(t,t)));
                float variation=.62+.24*sin(p.x*3.8+p.y*2.7+angle)+.14*sin(p.y*9.1-p.x*6.2-angle);
                return saturate(max(lobe,secondary)*variation);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.uv;
                float kind=i.data.x, seed=i.data.y;
                float mask;
                half3 pigment;
                if(kind<.5)
                {
                    mask=Drag(p,seed);
                    pigment=half3(.60,.66,.72);
                }
                else if(kind<1.5)
                {
                    mask=Shoe(p,seed);
                    pigment=half3(.58,.68,.77);
                }
                else if(kind<2.5)
                {
                    mask=Mop(p,seed);
                    pigment=half3(.69,.58,.54);
                }
                else if(kind<3.5)
                {
                    mask=Radiator(p,seed);
                    pigment=half3(.52,.70,.79);
                }
                else
                {
                    mask=SettledWear(p,seed);
                    pigment=half3(.55,.57,.60);
                }
                // Unit multiply exactly on every edge; there is no rectangular
                // transparent slab or alpha halo beyond the actual ink pattern.
                float edge=(1-smoothstep(.90,1,abs(p.x)))*(1-smoothstep(.90,1,abs(p.y)));
                half amount=saturate(mask*edge*i.data.z*1.22);
                return half4(1-pigment*amount,1);
            }
            ENDHLSL
        }
    }
}
