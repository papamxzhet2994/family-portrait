Shader "FamilyPortrait/Big Mouth Projectiles"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Mouthful"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Flight; // local clock, break-up progress, flash strength, detail
                float4 _Danger; // accessibility hue and blend
                float4 _Glint;
            CBUFFER_END

            struct Vertex
            {
                float3 local : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 motion : TEXCOORD0; // joint, wetness, distance along spine, dye weight
                float4 island : TEXCOORD1;
            };
            struct Surface
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 material : TEXCOORD2;
                float3 local : TEXCOORD3;
                half3 pigment : COLOR;
            };

            Surface Vert(Vertex i)
            {
                Surface o;
                float3 p = i.local;
                float3 n = i.normalOS;
                float t = _Flight.x;
                float joint = i.motion.x;
                float seed = i.island.w;
                if (abs(joint) == 1)
                {
                    float hinge = .5 + .5 * sin(t * 18);
                    float gape = .23 * hinge * hinge - .066;
                    p.z += joint * gape * saturate(1.18 - abs(p.x));
                    p.y += .10 * hinge * saturate(1.0 - abs(p.x));
                }
                else if (joint == 2)
                {
                    float angle = t * 14 + seed - i.motion.z * 4.2;
                    p.xy += float2(sin(angle),cos(angle)) * .24 * i.motion.z;
                }
                else if (joint == 3)
                {
                    float heave = .12 * sin(t * 19 + seed);
                    p.y += heave * (p.y + 1.1);
                    p.z -= heave * i.motion.z;
                }

                // Separate the islands into tumbling teeth, chips and wet fragments on contact.
                if (_Flight.y >= 0)
                {
                    float f = _Flight.y;
                    float a = f * (4 + 3 * cos(seed));
                    float sn = sin(a), cs = cos(a);
                    float2x2 spin = float2x2(cs, -sn, sn, cs);
                    float3 piece = p - i.island.xyz;
                    piece.xy = mul(spin, piece.xy);
                    n.xy = mul(spin, n.xy);
                    float3 eject = float3(cos(seed), .48 + .39 * sin(seed * 1.7), sin(seed));
                    eject.z = abs(eject.z) * .85;
                    p = (piece * (1 - smoothstep(.0,.90,f)) + i.island.xyz * (1 - f)) * _Flight.w;
                    p += eject * f * (3.4 + sin(seed * 4)) * _Flight.w;
                    p.y += (f * 2.8 - f * f * 5.1) * _Flight.w;
                }
                o.world = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                o.material = i.motion;
                o.local = i.local;
                o.pigment = i.color.rgb;
                return o;
            }

            half4 Frag(Surface i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 key = normalize(float3(-.44, .75, -.64));
                float facing = saturate(dot(n,v));
                float wet = i.material.y;
                // Darken the grooves between pink gums, ivory tips and the charred root.
                float3 dye = i.pigment * (.48 + .52 * i.pigment);
                if (i.material.x == 3)
                    dye = lerp(dye * float3(.29,.13,.14), dye, smoothstep(.19,.62,i.material.z));
                float value = max(dye.r,max(dye.g,dye.b));
                dye = lerp(dye, _Danger.rgb * value, _Danger.w * i.material.w);
                float mottling = sin(dot(i.local,float3(12,21,32))) * sin(dot(i.local,float3(31,-26,13)));
                float diffuse = (.22 + .76 * saturate(dot(n,key))) * (1 + .18 * mottling);
                float rim = pow(1 - facing, 3.2);
                float shine = pow(saturate(dot(n,normalize(v + key))), 22 + wet * 58);
                float3 surface = dye * diffuse + _Glint.rgb * (.078 * wet * value + .24 * rim);
                surface += float3(1,.95,.8) * shine * (1.15 * wet * _Flight.z);
                float border = 1 - smoothstep(.16, .37, facing);
                surface *= 1 - (.57 + .25 * _Glint.w) * border;
                float keyline = 1 - smoothstep(.075,.235,facing);
                surface = lerp(surface, lerp(_Glint.rgb, float3(1,.96,.85), .72), keyline * _Glint.w);
                return half4(surface,1);
            }
            ENDHLSL
        }
    }
}
