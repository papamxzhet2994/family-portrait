Shader "FamilyPortrait/StaticAntiqueMirror"
{
 Properties
 {
  _BaseMap("Silver backing (sRGB)",2D)="white"{}
  _BaseColor("Backing tint",Color)=(1,1,1,1)
  _StaticReflection("Neutral apartment panorama (linear EXR)",2D)="black"{}
  _Reflectivity("Silver reflectivity",Range(0,1))=.92
  _Roughness("Glass roughness",Range(.02,.5))=.10
  _ReflectionGain("Local reflection exposure",Range(.25,2))=.8
 }
 SubShader
 {
  Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
  LOD 150
  Pass
  {
   Name "MirrorForward"
   Tags { "LightMode"="UniversalForward" }
   ZWrite On Cull Back
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_StaticReflection); SAMPLER(sampler_StaticReflection);
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseMap_ST;
   half4 _BaseColor;
   half _Reflectivity, _Roughness, _ReflectionGain;
   CBUFFER_END
   struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
   Varyings vert(Attributes v)
   {
    Varyings o=(Varyings)0;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=TransformObjectToWorldNormal(v.normalOS);
    o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(o.positionCS.z);return o;
   }
   half4 frag(Varyings i):SV_Target
   {
    UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.normalWS);
    half3 v=GetWorldSpaceNormalizeViewDir(i.positionWS);
    half3 r=reflect(-v,n);
    // Captured at Y-up with camera aimed along room -Z. Convert with room-local yaw.
    float2 envUV=float2(atan2(r.x,-r.z)*(0.159154943)+.5,asin(clamp(r.y,-1,1))*.318309886+.5);
    half3 env=SAMPLE_TEXTURE2D_LOD(_StaticReflection,sampler_StaticReflection,envUV,_Roughness*7).rgb;
    half3 silver=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
    half facing=saturate(dot(n,v));half fresnel=.025+.975*pow(1-facing,5);
    half3 reflection=env*_ReflectionGain*silver*lerp(_Reflectivity,1.0h,fresnel);
    half3 diffuse=SampleSH(n)*silver*.04h;
    return half4(MixFog(reflection+diffuse,i.fog),1.0h);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
 FallBack "Universal Render Pipeline/Lit"
}
