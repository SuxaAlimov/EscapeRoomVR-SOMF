Shader "EscapeRoom/WindLeaf"
{
 Properties{_BaseColor("Leaf tint",Color)=(1,1,1,1)}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   V Vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.color=i.color*_BaseColor;o.uv=i.uv;return o;}
   half4 Frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);float2 p=i.uv*2-1;
    float width=.65*(1-pow(abs(p.y),1.4))*(1+.065*sin(p.y*48));
    clip(width-abs(p.x));clip(.99-abs(p.y));
    half vein=step(abs(p.x),.018)+step(abs(frac(p.y*4+abs(p.x)*2)-.5),.025)*.2;
    Light light=GetMainLight();half3 illumination=SampleSH(half3(0,1,0))+light.color*.5+half3(.1,.1,.1);
    return half4((i.color.rgb+vein*.04)*illumination,i.color.a);
   }
   ENDHLSL
  }
 }
}
