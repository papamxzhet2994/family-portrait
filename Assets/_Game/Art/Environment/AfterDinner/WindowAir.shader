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
                float4 _WindowDepth;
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
                        float2 aperture = source.xy / max(.05,source.z) + .5;
                        float2 lens = aperture-.5;
                        float cone = saturate((.25-dot(lens,lens))*20);
                        float fade = saturate((_AirFlow.y-source.z)*.65);
                        float density = 1+_AirFlow.x*(.46*s+.21*s*c);
                        float light = SAMPLE_TEXTURE2D_LOD(_Window,sampler_Window,aperture,2).r *
                            saturate(source.z*.22)*cone*fade*density;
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
                return half4(fog * (1-.6*occlusion), lerp(1,baseLight,_Shade) * (1-.85*occlusion));
            }
            ENDHLSL
        }
    }
}
