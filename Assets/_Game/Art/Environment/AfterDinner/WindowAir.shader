Shader "FamilyPortrait/Window Air"
{
    Properties
    {
        _Window ("Рама", 2D) = "white" {}
        _Shaft ("Свет из окна", Color) = (.44,.69,.83,1)
        _Shade ("Затемнение краёв", Range(0,1)) = .78
    }
    SubShader
    {
        Tags { "Queue"="Transparent-45" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Front ZWrite Off ZTest Always
            Blend One SrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_Window);
            SAMPLER(sampler_Window);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _Projector;
                float4 _Air;
                float4 _AirFlow;
                float4 _Staging, _Thresholds;
                float4 _PracticalA, _PracticalB, _PracticalAxisA, _PracticalAxisB;
                float _DampFinish;
                float _ShadowDepth;
                float4 _WindowDepth;
                float4 _PhysicalWindow;
                float4 _PlayerFoot;
                float4 _MonsterFoot;
                float4 _Arms;
                float4 _FirstWick;
                float4 _SecondWick;
                float4 _LampA, _LampB;
                half4 _LampColorA, _LampColorB;
                half4 _Shaft;
                half _Shade;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                return o;
            }
            float Contact(float3 hit, float4 foot, float falloff)
            {
                float3 d = hit - foot.xyz;
                return foot.w * exp2(-dot(d.xz,d.xz)*falloff) * saturate(1.3-abs(d.y)*5);
            }
            // Distance to the visible segment of the camera ray, in metres.
            float Flame(float3 hit, float3 view, float span, float4 wick)
            {
                float3 d = wick.xyz - hit;
                d -= view * clamp(dot(d,view),0,span);
                float r2 = dot(d,d);
                return wick.w * (.52 * exp2(-r2*1550) + .115 * exp2(-r2*124));
            }
            // Integrate only up to the nearest opaque surface, including moving actors.
            half3 LampGlow(float3 hit, float3 view, float span, float4 lamp, half3 tint)
            {
                float3 d = lamp.xyz - hit;
                float depth = dot(d,view);
                d -= view * clamp(depth,0,span);
                float r2 = dot(d,d);
                float visible = smoothstep(-.42,.04,depth);
                return tint * (lamp.w * visible * (.48 * exp2(-r2*17) + .09 * exp2(-r2*1.6)));
            }
            // A tapered penumbra cast by bare branches outside the projected window.
            float Twig(float2 p, float2 a, float2 b, float width)
            {
                float2 d = b-a;
                float t = saturate(dot(p-a,d)/dot(d,d));
                float r = length(p-a-d*t);
                return 1-smoothstep(.01,.18,r-width*(1-.82*t));
            }
            float Branches(float2 q)
            {
                float phase = _Air.x*.54 + _Staging.z*29;
                q.x *= _Staging.z>.5 ? -1 : 1;
                q.y += (_Staging.z-.5)*3 + .11*sin(phase+q.x*.47);
                float2 fork = float2(1.05,.48);
                float2 tip = float2(-.82,1.43+.09*sin(phase*1.35));
                float tree = Twig(q,float2(5,-2.2),fork,.22);
                tree = max(tree,Twig(q,fork,tip,.11));
                tree = max(tree,Twig(q,tip,float2(-3,1.26),.056));
                tree = max(tree,Twig(q,tip,float2(-1.85,3.8),.048));
                tree = max(tree,Twig(q,fork,float2(.54,3.7),.067));
                tree = max(tree,Twig(q,float2(2.78,-.7),float2(-1.16,-1.47),.095));
                return tree;
            }
            // Direct soft bounce at an actual emitter, sampled at the opaque
            // surface instead of integrated through air: no white billboard/halo,
            // no extra shadow-casting Unity lights, and no global exposure change.
            half3 PracticalBounce(float3 p, float3 n, float4 source, float4 axis)
            {
                float3 d = p-source.xyz;
                float r2 = dot(d,d);
                float3 ray = d*rsqrt(max(.0025,r2));
                float cone = smoothstep(.10,.78,dot(ray,normalize(axis.xyz)));
                float facing = saturate(dot(n,-ray)*.85+.15);
                float bounce = cone*facing*exp2(-r2*(axis.w>.5 ? 2.4 : 1.65));
                // A tiny local source-face term makes the glass/shade readable
                // without a ray-marched luminous ball or opaque fake sprite.
                float face = .38*exp2(-r2*110);
                half3 tint = lerp(half3(.27,.79,.53),half3(1,.63,.24),axis.w);
                return tint*(source.w*.17*min(1,bounce+face));
            }

            // Rough damp finish: a broad, shifted window-shaped reflection rather
            // than mirror-like SSR on every material. Sampling the room cookie
            // keeps the translucent panes consistent with that room's light.
            half3 DampReflection(float2 xy, float3 projected, float3 view)
            {
                float2 lens = projected.xy/max(.05,projected.z);
                // View-dependent elongation, plus gentle unevenness from old mop
                // strokes; no hard puddle boundaries or gameplay warning shapes.
                float stroke = sin(xy.x*1.6+sin(xy.y*.52)*1.3);
                float2 mirrorLens = lens*float2(.84,1.13) + view.xz*.052 + float2(stroke*.013,0);
                float halo = saturate((.27-dot(mirrorLens,mirrorLens))*12)*saturate(projected.z*.27);
                float pane = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,mirrorLens+.5,2.7).r;
                float wear = smoothstep(.15,.80,.52+.24*sin(xy.x*.64+xy.y*.45)
                    +.21*sin(xy.y*1.17+xy.x*.26));
                float broad = .23+.77*pane;
                return _Shaft.rgb*(.18 * halo * broad * (.25+.75*wear));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                float deviceDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, deviceDepth);
                #endif
                float3 hit = ComputeWorldSpacePosition(uv, deviceDepth, UNITY_MATRIX_I_VP);
                float3 p = TransformWorldToObject(hit);
                // Only grade opaque surfaces inside this apartment. Door transitions share the camera.
                clip(.501 - max(max(abs(p.x),abs(p.z)),abs(p.y)));
                float3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                float3 dir = TransformWorldToObjectDir(eye,false);
                float3 edge = (.5 - sign(dir)*p) / max(abs(dir),.00001);
                float span = min(edge.x,min(edge.y,edge.z));
                // Film cameras enter the beam. Stop at the lens, even inside the room.
                if (unity_OrthoParams.w < .5)
                    span = min(span, distance(_WorldSpaceCameraPos, hit));
                float3 source = mul(_Projector,float4(hit,1)).xyz;
                float3 delta = mul((float3x3)_Projector,eye) * (span / 12);
                float dither = frac(52.982 * frac(dot(i.pos.xy,float2(.06711,.005837))));
                source += delta*dither;
                float shafts = 0;
                float nearWindow = 0;
                // Behind the projector, every sample has zero weight. The ray is
                // linear in projector Z; leave a small margin for float rounding.
                [branch] if (_Air.y > .001 && _AirFlow.w > 0 && max(source.z, source.z + 12 * delta.z) > -.001)
                {
                    // Integrate a moving density wave in world space. Advance sin/cos
                    // by a fixed angle per step instead of evaluating noise per sample.
                    const float3 wave = float3(1.47,2.1,-.83);
                    float stepAngle = dot(eye,wave)*span/12;
                    float s,c,ds,dc;
                    sincos(dot(hit,wave)+stepAngle*dither+_Air.x*.19,s,c);
                    sincos(stepAngle,ds,dc);
                    [unroll] for (int j=0; j<12; ++j)
                    {
                        float2 aperture = source.xy / max(.05,source.z + _PhysicalWindow.x) + .5;
                        float2 lens = aperture-.5;
                        float cone = saturate((.25-dot(lens,lens))*20);
                        float fade = saturate((_AirFlow.y-source.z)*.65);
                        float density = 1+_AirFlow.x*(.46*s+.21*s*c);
                        float light = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,aperture,2).r *
                            lerp(saturate(source.z*.22),smoothstep(-.02,.36,source.z),_PhysicalWindow.y)*cone*fade*density;
                        shafts += light;
                        nearWindow += light * saturate(1.04 - source.z * _WindowDepth.y);
                        source += delta;
                        float next = s*dc+c*ds;
                        c = c*dc-s*ds;
                        s = next;
                    }
                    float forward = saturate(-dot(eye,normalize(_Projector[2].xyz)));
                    shafts *= 1+.85*forward*forward*forward;
                }
                float2 floorPos = p.xz * float2(16.4,12.4);
                float2 roomEdge = saturate((.50-abs(p.xz))*float2(7.7,7.1));
                float centre = smoothstep(0,1,roomEdge.x*roomEdge.y);
                float pools = saturate(1-length((floorPos - float2(6.6,5.4))*float2(.33,.31)))
                            + saturate(1-length((floorPos - float2(-5.4,4.7))*float2(.37,.45)));
                float distanceFade = saturate(1-dot(p.xz,p.xz)*1.95);
                float baseLight = lerp(.40,.81,distanceFade)*lerp(.68,1,centre);
                baseLight += pools*.52;
                float amount = _Air.y * span * .0012;
                half3 fog = _Shaft.rgb * (shafts * amount * _Air.w);
                // Denser, brighter air near the source. Keep the floor legible at
                // the far end of the shaft and leave other floors' profiles alone.
                [branch] if (_WindowDepth.x > 0 && _Air.y > .001)
                {
                    float side = saturate(.5 + p.x * _WindowDepth.z);
                    float farWall = smoothstep(-.24,.47,p.z) * saturate(span*.36);
                    float depth = _WindowDepth.x * _Air.y;
                    half3 sky = lerp(_Shaft.rgb,half3(.33,.56,.63),.45);
                    fog += sky * (nearWindow * amount * _Air.w * 3.8 * _WindowDepth.x);
                    fog += sky * (.023 * farWall * (.22 + side*side) * depth);
                    baseLight *= 1 - .22 * depth * smoothstep(.08,.51,-p.z);
                }
                fog += half3(.002,.003,.0045) * (_Air.y * saturate(span*.3));
                [branch] if (_LampA.w > 0 && _Air.y > .001)
                {
                    half3 glow = LampGlow(hit,eye,span,_LampA,_LampColorA.rgb);
                    if (_LampB.w > 0) glow += LampGlow(hit,eye,span,_LampB,_LampColorB.rgb);
                    fog += glow * _Air.y;
                }
                if (_FirstWick.w > 0)
                {
                    float warmth = Flame(hit,eye,span,_FirstWick) + Flame(hit,eye,span,_SecondWick);
                    fog += half3(1,.37,.056) * (warmth * _Air.y * 1.9);
                }
                float occlusion = 0;
                [branch] if (_PlayerFoot.w > 0)
                    occlusion = Contact(hit,_PlayerFoot,6.3);
                // Ordinary rooms have no Big Mouth. The three terms all multiply by
                // this same presence flag; skip their distance and exp2 work entirely.
                [branch] if (_MonsterFoot.w > 0)
                {
                    float4 left = float4(_Arms.x, _MonsterFoot.y, _Arms.y, _MonsterFoot.w);
                    float4 right = float4(_Arms.z, _MonsterFoot.y, _Arms.w, _MonsterFoot.w);
                    occlusion = max(occlusion, Contact(hit,_MonsterFoot,.94));
                    occlusion = max(occlusion, .8*max(Contact(hit,left,5),Contact(hit,right,5)));
                }
                float transmission = lerp(1,baseLight,_Shade);
                [branch] if (_Staging.w > 0 && _ShadowDepth > 0)
                {
                    float2 xy = p.xz * (_Staging.xy+.4);
                    float height = p.y*5.1+2.35;
                    float2 edgeDist = _Staging.xy*.5-abs(xy);
                    float2 open = float2(xy.x>0 ? _Thresholds.x : _Thresholds.y,
                                         xy.y>0 ? _Thresholds.z : _Thresholds.w);
                    float2 across = abs(xy.yx-edgeDist*.18);
                    float2 pool = (1-smoothstep(.65,.94+edgeDist*.32,across))
                                * exp2(-max(0,edgeDist)*1.25)*open;
                    float threshold = (pool.x+pool.y)*(1-smoothstep(.08,.38,abs(height)));
                    float foreground = 1-smoothstep(.0,2.4,edgeDist.y);
                    float pockets = smoothstep(.08,.42,dot(p.xz,p.xz));
                    float dim = .41*pockets + .23*foreground*step(xy.y,0);
                    float3 projected = mul(_Projector,float4(hit,1)).xyz;
                    float2 lens = projected.xy/max(.05,projected.z);
                    float mask = saturate((.25-dot(lens,lens))*14)*saturate(projected.z);
                    [branch] if (mask>.001 && _AirFlow.w>0)
                    {
                        float aperture = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,lens+.5,2).r;
                        float twigShade = Branches(lens*10)*mask*aperture;
                        dim += .44*twigShade + .14*mask*(1-aperture);
                        fog *= 1-.27*twigShade*_ShadowDepth;
                    }
                    float strength = _ShadowDepth*saturate(span*3);
                    transmission *= 1-strength*min(.68,dim);
                    half3 tint = _Staging.w==2 ? half3(.28,.62,.80) : half3(1,.51,.19);
                    fog += strength*(threshold*.34*tint + pockets*half3(.001,.003,.006));

                    // Reconstruct a local surface normal only in opted-in rooms.
                    // Gate depth discontinuities so objects don't receive a bright
                    // outline from neighbouring floor pixels in the depth buffer.
                    [branch] if (_DampFinish > 0 || _PracticalA.w > 0)
                    {
                        float3 surface = float3(xy.x,height,xy.y);
                        float3 dx = ddx(surface), dy = ddy(surface);
                        float3 normal = cross(dy,dx);
                        normal *= rsqrt(max(1e-10,dot(normal,normal)));
                        float3 view = normalize(dir*float3(_Staging.x+.4,5.1,_Staging.y+.4));
                        if (dot(normal,view)<0) normal = -normal;
                        float stable = 1-smoothstep(.22,.40,length(dx)+length(dy));
                        [branch] if (_DampFinish > 0 && _AirFlow.w > 0)
                        {
                            float floorOnly = (1-smoothstep(.045,.13,abs(height))) *
                                smoothstep(.82,.98,normal.y);
                            fog += strength*stable*floorOnly*_DampFinish*
                                   DampReflection(xy,projected,view);
                        }
                        if (_PracticalA.w > 0)
                            fog += stable*strength*PracticalBounce(surface,normal,_PracticalA,_PracticalAxisA);
                        if (_PracticalB.w > 0)
                            fog += stable*strength*PracticalBounce(surface,normal,_PracticalB,_PracticalAxisB);
                    }
                }
                return half4(fog * (1-.6*occlusion), transmission * (1-.85*occlusion));
            }
            ENDHLSL
        }
    }
}
