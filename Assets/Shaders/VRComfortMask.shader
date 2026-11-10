Shader "EscapeRoom/VRComfortMask"
{
    Properties { _Strength("Vignette",Range(0,1))=0 _Blackout("Blink",Range(0,1))=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength;float _Blackout;
            CBUFFER_END
            struct A { float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION;float4 clip:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.clip=o.positionCS;return o;}
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.clip.xy/i.clip.w*.5+.5;
                float radius=length((uv-.5)*float2(1.1,1));
                float inner=lerp(.76,.34,_Strength);
                return half4(0,0,0,max(_Blackout,smoothstep(inner,inner+.13,radius)*saturate(_Strength*2)));
            }
            ENDHLSL
        }
    }
}
