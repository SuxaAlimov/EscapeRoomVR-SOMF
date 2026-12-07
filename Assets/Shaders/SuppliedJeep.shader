Shader "Escape Room/Supplied Jeep"
{
 Properties {
 _BaseMap("Authored color",2D)="white"{}
 [Normal]_BumpMap("Authored normal",2D)="bump"{}
 _MetallicGlossMap("Metallic/smoothness",2D)="white"{}
 _BaseColor("Tint",Color)=(1,1,1,1)
 _LampEmissionColor("Lamp emission",Color)=(0,0,0,0)
 _Metallic("Metallic",Range(0,1))=1
 _Smoothness("Smoothness",Range(0,1))=1
 _BumpScale("Relief",Float)=1
 _Cutoff("Cutout",Float)=0
 _SrcBlend("Source blend",Float)=1
 _DstBlend("Destination blend",Float)=0
 _ZWrite("Depth write",Float)=1
 _Cull("Cull",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Name "JeepForward" Tags {"LightMode"="UniversalForward"}
 Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite] Cull [_Cull]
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

 TEXTURE2D(_MetallicGlossMap);SAMPLER(sampler_MetallicGlossMap);
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor,_LampEmissionColor;half _Metallic,_Smoothness,_BumpScale,_Cutoff;
 CBUFFER_END
 struct Attributes {
 float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 normalUV:TEXCOORD1;float2 metalUV:TEXCOORD2;half4 color:COLOR;
 UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 struct Varyings {
 float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float4 uv:TEXCOORD2;float2 metalUV:TEXCOORD3;half fog:TEXCOORD4;half4 color:COLOR;
 UNITY_VERTEX_INPUT_INSTANCE_ID
 UNITY_VERTEX_OUTPUT_STEREO
 };
 Varyings Vert(Attributes input) {
 Varyings output=(Varyings)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
 VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);output.positionCS=p.positionCS;output.positionWS=p.positionWS;
 output.normalWS=TransformObjectToWorldNormal(input.normalOS);output.uv=float4(input.uv,input.normalUV);output.metalUV=input.metalUV;output.color=input.color;output.fog=ComputeFogFactor(p.positionCS.z);return output;
 }
            half3 MappedNormal(float3 position,float2 uv,half3 tangentNormal,half3 normal)
            {
                float3 px=ddx(position),py=ddy(position);float2 ux=ddx(uv),uy=ddy(uv);float determinant=ux.x*uy.y-ux.y*uy.x;
                if(abs(determinant)<1e-10)return normal;
                float3 tangent=normalize((px*uy.y-py*ux.y)/determinant);
                float3 bitangent=normalize((py*ux.x-px*uy.x)/determinant);
                return normalize(tangent*tangentNormal.x+bitangent*tangentNormal.y+normal*tangentNormal.z);
            }

 half4 Frag(Varyings input):SV_Target {
 UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
 half4 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv.xy)*_BaseColor*input.color;clip(albedo.a-_Cutoff);
 half4 ms=SAMPLE_TEXTURE2D(_MetallicGlossMap,sampler_MetallicGlossMap,input.metalUV);
 half3 normal=MappedNormal(input.positionWS,input.uv.zw,UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,input.uv.zw),_BumpScale),NormalizeNormalPerPixel(input.normalWS));
 SurfaceData surface=(SurfaceData)0;surface.albedo=albedo.rgb;surface.alpha=albedo.a;surface.metallic=ms.r*_Metallic;surface.specular=half3(.04,.04,.04);surface.smoothness=ms.a*_Smoothness;surface.occlusion=1;surface.emission=_LampEmissionColor.rgb;surface.alpha=max(surface.alpha,saturate(max(_LampEmissionColor.r,max(_LampEmissionColor.g,_LampEmissionColor.b))));surface.normalTS=half3(0,0,1);
 InputData lighting=(InputData)0;lighting.positionWS=input.positionWS;lighting.positionCS=input.positionCS;lighting.normalWS=normal;lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
 lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);lighting.fogCoord=input.fog;lighting.vertexLighting=VertexLighting(input.positionWS,normal);lighting.bakedGI=SampleSH(normal);lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);lighting.shadowMask=half4(1,1,1,1);
 half4 color=UniversalFragmentPBR(lighting,surface);color.rgb=MixFog(color.rgb,input.fog);color.a=surface.alpha;return color;
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
 Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
