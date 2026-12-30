Shader "CoralRush/Rays"
{
    // Soft shafts of light. Colour and strength come from the current world.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" } Blend One One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _CR_Rays;
            struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};
            struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half k:TEXCOORD1;};
            V v(A i){V o;float3 w=TransformObjectToWorld(i.p.xyz);w.x+=sin(_Time.y*.25+w.z*.3)*1.1;o.p=TransformWorldToHClip(w);o.uv=i.uv;float d=w.z-_WorldSpaceCameraPos.z;o.k=saturate((d-6)*.07)*saturate((120-d)*.02)*(.6+.4*sin(_Time.y*.7+w.z*.9));return o;}
            half4 f(V i):SV_Target{half a=sin(saturate(i.uv.x)*3.14159);a*=a*i.uv.y*i.uv.y;return half4(_CR_Rays.rgb*a*i.k*.34,1);}
            ENDHLSL
        }
    }
}
