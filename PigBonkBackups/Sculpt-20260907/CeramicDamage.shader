Shader "PigBonk/CeramicDamage"
{
 Properties { _BaseColor("Arcade color",Color)=(1,.35,.5,1) _Damage("Damage",Range(0,1))=0 _Metallic("Legacy metallic",Range(0,1))=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _BaseColor; float _Damage; float _Metallic;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 local:TEXCOORD2;};
   V vert(A a){V o;o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.local=a.positionOS.xyz;return o;}
   float3 hash3(float3 p){return frac(sin(float3(dot(p,float3(127.1,311.7,74.7)),dot(p,float3(269.5,183.3,246.1)),dot(p,float3(113.5,271.9,124.6))))*43758.5453);}
   half4 frag(V i):SV_Target
   {
    float crack=0;
    if(_Damage>.2)
    {
     float3 p=i.local*14;float3 cell=floor(p),f=frac(p);float first=100,second=100,variation=0;
     for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)
     {float3 offset=float3(x,y,z),h=hash3(cell+offset);float d=length(offset+h-f);if(d<first){second=first;first=d;variation=h.x;}else second=min(second,d);}
     float growth=smoothstep(.2,.75,_Damage-variation*.22);
     crack=(1-smoothstep(.012,.028,second-first))*growth;
    }
    float3 base=lerp(_BaseColor.rgb,_BaseColor.rgb*float3(1.12,.48,.46),_Damage*.48);
    base=lerp(base,float3(.065,.016,.025),crack*.88);
    float3 n=normalize(i.normalWS);Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
    float facing=saturate(dot(n,light.direction));
    // Broad, matte cartoon bands: no porcelain hotspot, metal reflection or view-dependent shine.
    float band=.54+.24*smoothstep(.16,.22,facing)+.22*smoothstep(.62,.68,facing);
    float shadow=lerp(.73,1,light.shadowAttenuation);
    float3 lightTint=lerp(float3(1,1,1),saturate(light.color),.18);
    return half4(base*band*shadow*lightTint,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
