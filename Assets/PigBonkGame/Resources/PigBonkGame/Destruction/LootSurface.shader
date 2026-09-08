Shader "PigBonk/Loot Surface"
{
 Properties { _BaseColor("Tint",Color)=(1,1,1,1) _Fade("Visibility",Range(0,1))=1 _Glow("Glint",Range(0,3))=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float _Fade,_Glow;
   CBUFFER_END
   struct A {float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;};
   struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 c:COLOR;};
   V vert(A a){V v;v.world=TransformObjectToWorld(a.p.xyz);v.p=TransformWorldToHClip(v.world);v.normal=TransformObjectToWorldNormal(a.n);v.c=a.c*_BaseColor;return v;}
   half4 frag(V v):SV_Target
   {
    float noise=frac(52.9829189*frac(dot(v.p.xy,float2(.06711056,.00583715))));clip(_Fade-noise);
    Light l=GetMainLight(TransformWorldToShadowCoord(v.world));half3 n=normalize(v.normal);half diffuse=saturate(dot(n,l.direction));
    half light=.40+.64*diffuse*l.shadowAttenuation;half3 h=normalize(l.direction+GetWorldSpaceNormalizeViewDir(v.world));half spec=pow(saturate(dot(n,h)),40)*.28;
    return half4(v.c.rgb*light*l.color+spec*l.color+v.c.rgb*_Glow,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
