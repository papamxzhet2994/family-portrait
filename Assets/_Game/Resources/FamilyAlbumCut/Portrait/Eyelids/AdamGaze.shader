Shader "Hidden/FamilyPortrait/AdamGaze"
{
    Properties { _MainTex ("Face", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float2 _Look;

            half4 frag(v2f_img i) : SV_Target
            {
                // Both eyes occupy a 256 x 128 window of the existing 2048 atlas.
                // Its second cheek is laid out upside down. Work in each lid's frame.
                float2 pixel = i.uv * float2(256,128) + float2(1792,1344);
                bool left = pixel.x < 1900;
                float2 center = left ? float2(1815.5,1449) : float2(1991,1374);
                float2 across = left ? float2(.857,.515) : float2(-.997,.077);
                float2 up = float2(-across.y,across.x);
                float2 relative = pixel-center;
                float2 q = float2(dot(relative,across),dot(relative,up));
                // Hold corners, lashes and lower lid still while the pupil travels.
                float window = 1-smoothstep(.48,1,length(q / float2(13.2,5.9)));
                float2 shift = _Look * float2(-3.35,1.52);
                float2 offset = across*shift.x + up*shift.y;
                half4 c = tex2Dlod(_MainTex,float4((pixel-window*offset)/2048,0,0));
                float2 glint = q-shift-float2(-1.6,1.3);
                c.rgb += .13 * window * exp(-dot(glint,glint)*1.25);
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            // In the dim apartment a wider pupil keeps the eye line legible
            // after mip filtering, particularly on Sonya's light irises.
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment iris
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 iris(v2f_img i) : SV_Target
            {
                half4 c = tex2D(_MainTex,i.uv);
                float2 p = i.uv*512;
                float2 q = p - (p.x+p.y<512 ? float2(150,153) : float2(362,361));
                float r = length(q);
                c.rgb *= lerp(.45,1,smoothstep(51,62,r));
                c.rgb *= lerp(.035,1,smoothstep(26,31,r));
                float2 glint = q-float2(-14,16);
                c.rgb += .72*exp(-dot(glint,glint)/67);
                return c;
            }
            ENDHLSL
        }
    }
}
