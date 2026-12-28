Shader "FamilyPortrait/Album Lamp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Разворот", 2D) = "white" {}
        _Strength ("Свет и пыль", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half _Strength;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.uv = uv;
                o.color = color;
                return o;
            }
            // Each mote stays inside its own cell. No screen noise or frame-dependent seed.
            float Dust(float2 grid, float t)
            {
                float2 id = floor(grid);
                float seed = frac(52.982 * frac(dot(id,float2(.06711,.005837))));
                float phase = t*(.27+.3*seed) + seed*93;
                float2 shift = .29*float2(sin(phase),cos(phase*1.23));
                float2 d = frac(grid)-.5-shift;
                float r = dot(d,d);
                return seed*seed*(.68+.26*sin(phase*2))*(exp2(-r*3900)+.14*exp2(-r*370));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 paper = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;
                float2 p = (i.uv-float2(.36,.88))*float2(1.778,1);
                float lamp = exp2(-dot(p,p)*2.65);
                float shaft = exp2(-pow(abs(p.x+.33*p.y),2)*13);
                float motes = Dust(p*13,_Time.y)+.56*Dust(p*21+31,_Time.y*.76);
                half3 lit = paper.rgb * lerp(half3(.90,.93,.97),half3(1.12,1.055,.98),lamp);
                lit += half3(1,.68,.34)*shaft*(.018+.64*motes);
                return half4(lerp(paper.rgb,lit,_Strength),paper.a);
            }
            ENDHLSL
        }
    }
}
