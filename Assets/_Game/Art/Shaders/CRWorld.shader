Shader "CoralRush/World"
{
    Properties { _BaseMap("Palette",2D)="white"{} _GlowMap("Glow",2D)="black"{} _Tint("Tint",Color)=(1,1,1,1) _GlowDay("Glow by day",Range(0,4))=0.35 _GlowNight("Glow at night",Range(0,6))=1.6 _Rim("Rim",Range(0,1))=0 _Gloss("Gloss",Range(0,1))=0.15 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "CRCommon.hlsl"
            struct A{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 w:TEXCOORD2;half4 af:TEXCOORD3;};
            V v(A i){V o;UNITY_SETUP_INSTANCE_ID(i);o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(CRBend(o.w));o.uv=i.uv;o.n=TransformObjectToWorldNormal(i.n);o.af=half4(SampleSH(o.n),ComputeFogFactor(o.p.z));return o;}
            half4 f(V i):SV_Target
            {
                half3 n=normalize(i.n),c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_Tint.rgb,g=SAMPLE_TEXTURE2D(_GlowMap,sampler_GlowMap,i.uv).rgb;
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half nl=dot(n,l.direction),lit=smoothstep(-0.12h,0.85h,nl)*lerp(1.0h,l.shadowAttenuation,step(0,nl)),e=normalize(_WorldSpaceCameraPos-i.w).y;
                half3 view=normalize(_WorldSpaceCameraPos-i.w),h=normalize(view+l.direction);
                half grad=lerp(0.86h,1.0h,saturate(i.w.y*0.35h+saturate(n.y)));
                half3 o=c*(i.af.rgb*grad+l.color*lit)+l.color*pow(saturate(dot(n,h)),40)*_Gloss*lit;
                o+=_Rim*pow(1-saturate(dot(n,view)),3)*(i.af.rgb+l.color*0.4h);
                o+=g*lerp(_GlowDay,_GlowNight,_CR_Night);
                return half4(MixFog(o,i.af.w),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "CRCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A{float4 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            float4 v(A i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);float4 p=TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz),TransformObjectToWorldNormal(i.n),_LightDirection));return ApplyShadowClamping(p);}
            half4 f():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "CRCommon.hlsl"
            struct A{float4 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
            float4 v(A i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);return TransformWorldToHClip(CRBend(TransformObjectToWorld(i.p.xyz)));}
            half4 f(float4 p:SV_POSITION):SV_Target{return p.z;}
            ENDHLSL
        }
    }
}
