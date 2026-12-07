Shader "Escape Room/Haunted Portrait"
{
 Properties {
  _BaseMap("Original oil painting",2D)="white"{}
  _ScareMap("Painted changed pose",2D)="white"{}
  _Family("Family painting",Float)=0
  _Blood("Blood tears",Range(0,1))=0
  _Turn("Painted animation",Range(0,1))=0
  _BloodAge("Blood clock",Float)=0
  _EffectAge("Scare clock",Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass {
   Name "PaintedHaunting" Tags {"LightMode"="UniversalForward"}
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
   TEXTURE2D(_ScareMap);SAMPLER(sampler_ScareMap);
   CBUFFER_START(UnityPerMaterial)
   half _Family,_Blood,_Turn;float _BloodAge,_EffectAge;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {
    float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
   };
   V Vert(A input) {
    V o=(V)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);o.positionCS=p.positionCS;o.positionWS=p.positionWS;
    o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.uv=input.uv;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   float Oval(float2 uv,float2 center,float2 radius) {return 1-smoothstep(.76,1,length((uv-center)/radius));}
   float Tear(float2 uv,float2 eye,float seed) {
    float growth=pow(saturate(_Blood),.72)*(.20+.035*seed);
    float down=eye.y-uv.y;
    float x=eye.x+sin(down*58+seed)*.0015+down*.009*(seed-1);
    float width=.0035+.0012*sin(down*39+seed);
    float bloodTrail=(1-smoothstep(width,width+.002,abs(uv.x-x)))*smoothstep(0,.01,down)*smoothstep(-.004,.012,growth-down);
    float pulse=.001*sin(_BloodAge*4+seed);
    float drop=Oval(uv,float2(eye.x+sin(growth*58+seed)*.0015+growth*.009*(seed-1),eye.y-growth+pulse),float2(.0048,.010));
    return saturate(max(bloodTrail,drop)*smoothstep(0,.08,_Blood));
   }
   void Head(int id,out float2 center,out float2 radius,out float angle,out float delay) {
    center=float2(.595,.925);radius=float2(.145,.14);angle=.72;delay=0;
    if(id==1){center=float2(.18,.765);radius=float2(.14,.16);angle=.65;delay=.10;}
    if(id==2){center=float2(.345,.68);radius=float2(.16,.16);angle=.85;delay=.05;}
    if(id==3){center=float2(.775,.61);radius=float2(.16,.18);angle=.70;delay=.18;}
    if(id==4){center=float2(.565,.37);radius=float2(.16,.17);angle=.78;delay=.29;}
   }
   half3 Painting(float2 uv) {
    half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    if(_Family>.5) {
     float weight=0,phase=0,angle=0;float2 pivot=0;
     [unroll]for(int i=0;i<5;i++) {
      float2 center,radius;float turnAngle,delay;Head(i,center,radius,turnAngle,delay);
      float mask=Oval(uv,center,radius);
      if(mask>weight){weight=mask;phase=smoothstep(0,1,saturate((_Turn-delay)/.40));angle=turnAngle;pivot=center;}
     }
     float a=-angle*phase;float2 delta=uv-pivot;
     float2 rotated=pivot+float2(delta.x*cos(a)-delta.y*sin(a),delta.x*sin(a)+delta.y*cos(a));
     half3 moving=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,lerp(uv,rotated,weight)).rgb;
     half3 turned=SAMPLE_TEXTURE2D(_ScareMap,sampler_ScareMap,uv).rgb;
     return lerp(moving,turned,weight*smoothstep(.50,.94,phase));
    }
    float tears=max(max(Tear(uv,float2(.452,.727),.4),Tear(uv,float2(.588,.725),1.8)),max(Tear(uv,float2(.463,.723),1.0)*.72,Tear(uv,float2(.600,.723),2.2)*.72));
    half3 wet=half3(.22,.005,.009)*( .83+.17*sin(uv.y*147));
    base=lerp(base,wet,tears*.90);
    float opening=smoothstep(0,1,_Turn);float2 center=lerp(float2(.521,.600),float2(.521,.552),opening);
    float2 scareUV=float2(uv.x,.552+(uv.y-center.y)/max(.04,opening));
    float mouth=Oval(uv,center,float2(.145,.16*max(.03,opening)))*opening;
    half3 opened=SAMPLE_TEXTURE2D(_ScareMap,sampler_ScareMap,saturate(scareUV)).rgb;
    return lerp(base,opened,mouth);
   }
   half4 Frag(V input):SV_Target {
    UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    half3 paint=Painting(input.uv),normal=NormalizeNormalPerPixel(input.normalWS);
    SurfaceData surface=(SurfaceData)0;surface.albedo=paint;surface.alpha=1;surface.normalTS=half3(0,0,1);surface.smoothness=.10h;surface.occlusion=1;
    surface.emission=paint*(_Blood*.025h+_Turn*.035h);
    InputData lighting=(InputData)0;lighting.positionWS=input.positionWS;lighting.positionCS=input.positionCS;lighting.normalWS=normal;
    lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);
    lighting.vertexLighting=VertexLighting(input.positionWS,normal);lighting.bakedGI=SampleSH(normal);lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);lighting.shadowMask=half4(1,1,1,1);
    half4 color=UniversalFragmentPBR(lighting,surface);color.rgb=MixFog(color.rgb,input.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
 Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
