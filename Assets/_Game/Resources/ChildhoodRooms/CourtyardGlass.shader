Shader "FamilyPortrait/Environment/CourtyardGlass"
{
    Properties
    {
        _Backdrop("Intro night street", 2D) = "black" {}
        _Variation("Courtyard variation", Float) = 0
        _Side("Window side", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Intro courtyard and glazing"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Backdrop);
            SAMPLER(sampler_Backdrop);
            CBUFFER_START(UnityPerMaterial)
                float _Variation, _Side;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 local : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.local=p; o.uv=uv;
                return o;
            }
            float Random(float2 p){return frac(sin(dot(p,float2(123.4,345.6)))*43758.5453);}
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(Random(i),Random(i+float2(1,0)),f.x),
                    lerp(Random(i+float2(0,1)),Random(i+1),f.x),f.y);
            }
            float WindowSquare(float v){return v*v;}
            float Segment(float2 p,float2 a,float2 b,float radius)
            {
                float2 v=b-a;
                float d=length(p-a-v*saturate(dot(p-a,v)/max(dot(v,v),.0001)));
                return 1-smoothstep(radius,radius+.004,d);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 camera=TransformWorldToObject(_WorldSpaceCameraPos);
                float3 ray=normalize(i.local-camera);
                float2 uv=i.uv;
                // The exact Night street asset from the opening cinematic,
                // projected onto a distant virtual plane, as in BedroomWindowView.
                // A different projection is used for the near silhouette and
                // the pane's reflection. No full-size exterior spills outside
                // the procedurally generated wall or blocks gameplay.
                float2 shift=float2(clamp(ray.x,-.75,.75)*.14,
                    clamp(ray.y+.70,-.5,.5)*.13);
                float2 background=uv*float2(.85,.65)+float2(.075,.145)+shift*.55;
                background.x+=sin(_Variation*2)*.028;
                background=saturate(background);
                float3 view=SAMPLE_TEXTURE2D(_Backdrop,sampler_Backdrop,background).rgb*
                    float3(2.45,2.51,2.63);
                // The foreground boughs also move independently in the
                // cutscene. Keep these thin and dark, behind the glass.
                float2 tree=uv+shift*1.6;
                tree.x+=sin(_Time.y*.29+_Variation)*.005*tree.y*tree.y;
                float branch=Segment(tree,float2(.025,-.13),float2(.13,.74),.009);
                branch=max(branch,Segment(tree,float2(.13,.74),float2(.19,1.18),.005));
                branch=max(branch,Segment(tree,float2(.09,.43),float2(.35,.91),.006));
                branch=max(branch,Segment(tree,float2(.24,.69),float2(.44,.77),.003));
                branch=max(branch,Segment(tree,float2(.95,-.14),float2(.88,.52),.011));
                branch=max(branch,Segment(tree,float2(.88,.52),float2(.72,.93),.007));
                branch=max(branch,Segment(tree,float2(.88,.52),float2(1.03,.86),.004));
                view=lerp(view,float3(.019,.028,.041),branch*.77);

                // Like the cinematic, the pane itself carries a restrained
                // cool tint, dirt around its edges and a separate reflection.
                float3 V=-ray;
                float fresnel=.035+.42*pow(1-saturate(dot(V,float3(0,0,-1))),4);
                float2 q=uv+float2(V.x*.16,(V.y-.72)*.32);
                float diagonal=q.x+.43*q.y;
                float broad=exp(-WindowSquare((diagonal-.90)*6.5));
                float lineGlow=exp(-WindowSquare((diagonal-.87)*32))*.08;
                float2 warmUV=(q-float2(_Side<0?.29:.75,.62))*float2(4.5,3);
                float warmReflection=exp(-dot(warmUV,warmUV));
                float edge=1-smoothstep(0,.085,min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
                float grime=Noise(uv*float2(80,13)+_Variation)*.027;
                float streak=pow(saturate(Noise(uv*float2(77,2))),13)*.026;
                view=view*(.91-edge*.20)+float3(.08,.14,.19)*(fresnel+broad*.34+lineGlow+grime+streak);
                view+=float3(.24,.125,.052)*warmReflection*(.07+fresnel*.68);
                return half4(view,1);
            }
            ENDHLSL
        }
    }
}
