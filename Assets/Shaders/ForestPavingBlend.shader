Shader "Escape Room/Forest Paving Blend"
{
    Properties
    {
        _PavingBaseMap("Supplied stone/leaves color",2D)="white"{}
        [Normal]_PavingNormalMap("Supplied paving normal",2D)="bump"{}
        _PavingORMMap("Supplied occlusion/roughness/metallic",2D)="white"{}
        _PavingNormalScale("Paving relief",Range(0,2))=1
        _GroundMap("Existing forest ground",2D)="white"{}
        [Normal]_GroundNormalMap("Existing ground normal",2D)="bump"{}
        _GroundColor("Ground tint",Color)=(1,1,1,1)
        _GroundNormalScale("Ground relief",Float)=.65
        _GroundSmoothness("Ground smoothness",Range(0,1))=.16
        _GroundMetallic("Ground metallic",Range(0,1))=0
        [HideInInspector]_BaseMap("Depth alpha",2D)="white"{}
        [HideInInspector]_BaseColor("Depth tint",Color)=(1,1,1,1)
        [HideInInspector]_Cutoff("Cutoff",Float)=.5
        [HideInInspector]_Cull("Cull",Float)=2
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
        Pass
        {
            Name "PavingForward"
            Tags {"LightMode"="UniversalForward"}
            ZWrite On ZTest LEqual Cull Back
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
            TEXTURE2D(_PavingBaseMap);SAMPLER(sampler_PavingBaseMap);
            TEXTURE2D(_PavingNormalMap);SAMPLER(sampler_PavingNormalMap);
            TEXTURE2D(_PavingORMMap);SAMPLER(sampler_PavingORMMap);
            TEXTURE2D(_GroundMap);SAMPLER(sampler_GroundMap);
            TEXTURE2D(_GroundNormalMap);SAMPLER(sampler_GroundNormalMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _GroundMap_ST;
                half4 _GroundColor;
                half _GroundNormalScale,_GroundSmoothness,_GroundMetallic,_PavingNormalScale;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float2 groundUV:TEXCOORD1;half4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float4 uv:TEXCOORD2;half weight:TEXCOORD3;half fog:TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output=(Varyings)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,output);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position=GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS=position.positionCS;output.positionWS=position.positionWS;output.normalWS=TransformObjectToWorldNormal(input.normalOS);
                output.uv=float4(input.uv,input.groundUV*_GroundMap_ST.xy+_GroundMap_ST.zw);output.weight=input.color.r;output.fog=ComputeFogFactor(position.positionCS.z);return output;
            }
            half3 MappedNormal(float3 position,float2 uv,half3 tangentNormal,half3 normal)
            {
                float3 px=ddx(position),py=ddy(position);float2 ux=ddx(uv),uy=ddy(uv);float determinant=ux.x*uy.y-ux.y*uy.x;
                if(abs(determinant)<1e-10)return normal;
                float3 tangent=normalize((px*uy.y-py*ux.y)/determinant);
                float3 bitangent=normalize((py*ux.x-px*uy.x)/determinant);
                return normalize(tangent*tangentNormal.x+bitangent*tangentNormal.y+normal*tangentNormal.z);
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 orm=SAMPLE_TEXTURE2D(_PavingORMMap,sampler_PavingORMMap,input.uv.xy).rgb;
                half weight=saturate(input.weight-(1-orm.r)*input.weight*(1-input.weight)*.8h);
                half3 paving=SAMPLE_TEXTURE2D(_PavingBaseMap,sampler_PavingBaseMap,input.uv.xy).rgb;
                half3 ground=SAMPLE_TEXTURE2D(_GroundMap,sampler_GroundMap,input.uv.zw).rgb*_GroundColor.rgb;
                half3 geometric=NormalizeNormalPerPixel(input.normalWS);
                half3 pn=UnpackNormalScale(SAMPLE_TEXTURE2D(_PavingNormalMap,sampler_PavingNormalMap,input.uv.xy),_PavingNormalScale);
                half3 gn=UnpackNormalScale(SAMPLE_TEXTURE2D(_GroundNormalMap,sampler_GroundNormalMap,input.uv.zw),_GroundNormalScale);
                half3 normal=normalize(lerp(MappedNormal(input.positionWS,input.uv.zw,gn,geometric),MappedNormal(input.positionWS,input.uv.xy,pn,geometric),weight));
                SurfaceData surface=(SurfaceData)0;surface.albedo=lerp(ground,paving,weight);surface.metallic=lerp(_GroundMetallic,0,weight);surface.specular=half3(.04,.04,.04);
                surface.smoothness=lerp(_GroundSmoothness,1-orm.g,weight);surface.occlusion=lerp(1,orm.r,weight);surface.alpha=1;surface.normalTS=half3(0,0,1);
                InputData lighting=(InputData)0;lighting.positionWS=input.positionWS;lighting.positionCS=input.positionCS;lighting.normalWS=normal;lighting.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord=TransformWorldToShadowCoord(input.positionWS);lighting.fogCoord=input.fog;lighting.vertexLighting=VertexLighting(input.positionWS,normal);lighting.bakedGI=SampleSH(normal);
                lighting.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);lighting.shadowMask=half4(1,1,1,1);
                half4 color=UniversalFragmentPBR(lighting,surface);color.rgb=MixFog(color.rgb,input.fog);return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
