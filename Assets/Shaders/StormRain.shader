Shader "EscapeRoom/StormRain"
{
 Properties{_BaseColor("Rain tint",Color)=(.65,.76,.88,.5)}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   V Vert(A input){V output;UNITY_SETUP_INSTANCE_ID(input);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);output.positionCS=TransformObjectToHClip(input.positionOS.xyz);output.color=input.color*_BaseColor;output.uv=input.uv;return output;}
   half4 Frag(V input):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);half2 p=abs(input.uv*2-1);half a=saturate(1-p.x*2)*saturate(1-p.y*p.y);return half4(input.color.rgb,input.color.a*a);}
   ENDHLSL
  }
 }
}
