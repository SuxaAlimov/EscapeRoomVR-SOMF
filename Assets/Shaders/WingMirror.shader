Shader "EscapeRoom/WingMirror"
{
 Properties{_MirrorLeft("Left eye",2D)="black"{} _MirrorRight("Right eye",2D)="black"{}}
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20"}
  Pass
  {
   Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MirrorLeft);SAMPLER(sampler_MirrorLeft);TEXTURE2D(_MirrorRight);SAMPLER(sampler_MirrorRight);
   CBUFFER_START(UnityPerMaterial)
   float4x4 _ReflectionLeftVP,_ReflectionRightVP;float _MirrorFlipY;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 positionCS:SV_POSITION;float4 screen:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   V Vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(i.positionOS.xyz);float4 world=float4(TransformObjectToWorld(i.positionOS.xyz),1);
   o.screen=mul(_ReflectionLeftVP,world);
   #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
    if(unity_StereoEyeIndex==1)o.screen=mul(_ReflectionRightVP,world);
   #endif
   return o;}
   half4 Frag(V i):SV_Target
   {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);float2 uv=i.screen.xy/i.screen.w*.5+.5;if(_MirrorFlipY>.5)uv.y=1-uv.y;
    half3 color=SAMPLE_TEXTURE2D(_MirrorLeft,sampler_MirrorLeft,uv).rgb;
    #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
     if(unity_StereoEyeIndex==1)color=SAMPLE_TEXTURE2D(_MirrorRight,sampler_MirrorRight,uv).rgb;
    #endif
    return half4(color*half3(.88,.94,.95),1);
   }
   ENDHLSL
  }
 }
}
