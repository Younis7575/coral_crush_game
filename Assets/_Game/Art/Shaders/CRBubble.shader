Shader "CoralRush/Bubble"
{
    // Thin glassy film: bright at the edge, almost invisible in the middle.
    Properties { _Color("Film",Color)=(.5,.95,1,.55) _Edge("Edge",Range(.5,6))=2.6 _Fill("Centre",Range(0,.5))=.05 _Shine("Highlight",Range(0,2))=.8 _Wobble("Wobble",Range(0,.1))=.02 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; half _Edge,_Fill,_Shine,_Wobble;
            CBUFFER_END
            struct A{float4 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 p:SV_POSITION;half3 n:TEXCOORD0;half3 e:TEXCOORD1;};
            V v(A i){V o;UNITY_SETUP_INSTANCE_ID(i);i.p.xyz*=1+_Wobble*sin(_Time.y*3+i.p.y*7+i.p.x*5);float3 w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(w);o.n=TransformObjectToWorldNormal(i.n);o.e=_WorldSpaceCameraPos-w;return o;}
            half4 f(V i):SV_Target
            {
                half3 n=normalize(i.n),e=normalize(i.e); half r=pow(1-saturate(dot(n,e)),_Edge); half s=pow(saturate(dot(n,normalize(e+half3(.45,.9,-.2)))),70)*_Shine;
                half3 c=_Color.rgb+half3(.25,-.05,.2)*sin(n.y*4+_Time.y)*.35+s; return half4(c,saturate(_Fill+r*_Color.a+s));
            }
            ENDHLSL
        }
    }
}
