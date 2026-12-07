Shader "EscapeRoom/DreamFilm"
{
    Properties
    {
        [PerRendererData] _MainTex("Memory",2D)="white" {}
        _Color("Tint",Color)=(1,1,1,1)
        _Grain("Film Grain",Range(0,.05))=.009
        _Vignette("Vignette",Range(0,1))=.24
    }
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
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Grain,_Vignette;
            CBUFFER_END
            struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            V Vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv;o.color=i.color*_Color;return o;}
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)*i.color;
                float2 p=i.uv*2-1;float edge=smoothstep(.15,1.45,dot(p,p));
                float grain=frac(sin(dot(floor(i.uv*900),float2(12.9898,78.233))+floor(_Time.y*12))*43758.5453)-.5;
                c.rgb=c.rgb*(1-edge*_Vignette)+grain*_Grain;return c;
            }
            ENDHLSL
        }
    }
}
