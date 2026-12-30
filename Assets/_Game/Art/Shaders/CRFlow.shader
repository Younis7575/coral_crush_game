Shader "CoralRush/Flow"
{
    // Streams of light. The tunnel of an ocean current, and (with _Lane) the warning in front of the shark.
    Properties { _Tint("Tint",Color)=(.4,.9,1,1) [Toggle]_Lane("Lane warning",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "CRFlow.hlsl"
            ENDHLSL
        }
    }
}
