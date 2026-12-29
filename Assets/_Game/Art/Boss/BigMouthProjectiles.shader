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
                float4 _LeftHand;
                float4 _RightHand;
                float4 _BudOffset;
                float _SchoolShot;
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

                else if (abs(joint) >= 4)
                {
                    float snap = smoothstep(.04, .46, t);
                    float ease = smoothstep(.42, 1, t);
                    if (abs(joint) == 4 || abs(joint) == 5)
                    {
                        // Paired scythes fold together around two roots.
                        float angle = sign(joint) * (.35 * snap - .28 * ease - .13);
                        float2x2 hinge = float2x2(cos(angle), -sin(angle), sin(angle), cos(angle));
                        p.xz = mul(hinge, p.xz);
                        n.xz = mul(hinge, n.xz);
                        if (abs(joint) == 4) p.y *= 1 - .76 * snap;
                    }
                    else if (joint == 6)
                    {
                        float rise = sin(3.14159 * pow(saturate(t), .68));
                        p.y *= .16 + rise;
                        p.xz *= .52 + .48 * smoothstep(0, .54, t);
                    }
                    else if (joint == 7)
                    {
                        float angle = t * (4 + 3 * cos(seed));
                        float2x2 tumble = float2x2(cos(angle), -sin(angle), sin(angle), cos(angle));
                        float3 chip = p - i.island.xyz;
                        chip.xy = mul(tumble, chip.xy);
                        n.xy = mul(tumble, n.xy);
                        p = chip * (1 - smoothstep(.45, 1, t)) + i.island.xyz;
                        p.xz *= .26 + .74 * (2-t)*t;
                        p.y += t*(1-t)*(1.55 + .84*cos(seed)) - .12*t;
                    }
                    else if (joint == 8 || joint == 9)
                    {
                        float angle = joint == 8 ? t*7.2 : -.66 + 1.24*snap + .19*ease;
                        float2x2 turn = float2x2(cos(angle), -sin(angle), sin(angle), cos(angle));
                        p.xz = mul(turn, p.xz);
                        n.xz = mul(turn, n.xz);
                        if (joint == 9) p.y += .14 - .23*snap;
                    }
                    else if (abs(joint) == 10)
                    {
                        float beat = smoothstep(0, .29, t - .09 * sign(joint));
                        float4 hand = joint < 0 ? _LeftHand : _RightHand;
                        if (hand.w > .5)
                        {
                            p -= float3(sign(joint)*.43, 0, .52);
                            p *= .70;
                            p.z += .10 * (beat - ease);
                            p += TransformWorldToObject(hand.xyz);
                        }
                        else p.z += -.32 + .39 * beat - .24 * ease;
                    }
                    else if (joint == 11)
                    {
                        p.xy *= .42 + .71*snap;
                        p.z += t * (.45 + .22 * cos(seed));
                    }
                    else if (joint == 12)
                    {
                        // Paired stingers follow the two offset head thrusts. The
                        // single central barb stays on the middle beat.
                        float side = sign(i.island.x);
                        float delay = .10 * side;
                        float thrust = smoothstep(.08, .46, t - delay);
                        float withdraw = smoothstep(.46, .95, t - delay);
                        p.z *= .51 + .55*thrust - .49*withdraw;
                        float extension = thrust - withdraw;
                        p.y += .10 * extension * i.motion.z;
                        if (_BudOffset.w > .5)
                        {
                            p += side * (_BudOffset.xyz - float3(.145, 0, 0));
                            p.z += .39 * extension;
                        }
                    }
                    else if (joint == 13) p.y *= .85 + .49*sin(t*9 + seed);
                }

                // One local unit is the sweep radius. Ease the moving tips inside it
                // after the jaw and nerves flex, leaving room for the ink shell.
                if (_SchoolShot > .5)
                {
                    float radius = length(p);
                    float limit = i.motion.w < 0 ? 1 : .93;
                    float over = max(0, radius - (limit - .08));
                    float inset = over * over / (over + .08);
                    p *= 1 - inset / max(radius, .001);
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
                if (i.material.w < 0) return half4(.009,.004,.014,1); // School inverted hull
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 key = normalize(float3(-.44, .75, -.64));
                float facing = saturate(dot(n,v));
                float wet = i.material.y * (abs(i.material.x) >= 4 ? .68 : 1);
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
                if (_SchoolShot > .5)
                {
                    // Keep the enamel and the wet glint distinct from the coloured
                    // tissue. The silhouette stays dark across both tile and timber.
                    float enamel = smoothstep(.28, .53, min(i.pigment.r, min(i.pigment.g, i.pigment.b)));
                    float3 body = lerp(dye, _Glint.rgb * value, .24);
                    body = lerp(body, float3(1,.93,.79), enamel);
                    surface = body * (.57 + .74 * diffuse);
                    surface += float3(1,.96,.89) * (shine * wet * _Flight.z + .18 * enamel);
                    float outline = 1 - smoothstep(.12, .29 + .09 * _Glint.w, facing);
                    return half4(lerp(surface, float3(.014,.009,.023), outline), 1);
                }
                surface *= 1 - (.57 + .25 * _Glint.w) * border;
                float keyline = 1 - smoothstep(.075,.235,facing);
                surface = lerp(surface, lerp(_Glint.rgb, float3(1,.96,.85), .72), keyline * _Glint.w);
                return half4(surface,1);
            }
            ENDHLSL
        }
    }
}
