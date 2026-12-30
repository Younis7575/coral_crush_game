Shader "CoralRush/World"
{
    Properties { _BaseMap("Palette",2D)="white"{} _GlowMap("Glow",2D)="black"{} _Tint("Tint",Color)=(1,1,1,1) _Motion("Tail, pulse, wings, sway",Vector)=(0,0,0,0) _GlowDay("Glow in bright water",Range(0,4))=0.45 _GlowNight("Glow in dark water",Range(0,6))=1.7 _Rim("Rim",Range(0,1))=0 _Gloss("Gloss",Range(0,1))=0.15 _Grain("Surface grain",Range(0,1))=1 }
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
            struct A{float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;half3 n:TEXCOORD1;float3 w:TEXCOORD2;half4 af:TEXCOORD3;half ao:TEXCOORD4;};
            V v(A i){V o;UNITY_SETUP_INSTANCE_ID(i);o.w=CRMove(i.p.xyz);o.p=TransformWorldToHClip(CRBend(o.w));o.uv=i.uv;o.ao=i.c.r;o.n=TransformObjectToWorldNormal(i.n);o.af=half4(SampleSH(o.n),ComputeFogFactor(o.p.z));return o;}
            half4 f(V i):SV_Target
            {
                half3 n=normalize(i.n),c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_Tint.rgb,g=SAMPLE_TEXTURE2D(_GlowMap,sampler_GlowMap,i.uv).rgb;
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half nl=dot(n,l.direction),lit=smoothstep(-0.12h,0.85h,nl)*lerp(1.0h,l.shadowAttenuation,step(0,nl));
                half3 view=normalize(_WorldSpaceCameraPos-i.w),h=normalize(view+l.direction);
                // Fine grain, so that large surfaces do not look like plastic.
                half2 k=abs(n.xz);float2 q=n.y>.6h?i.w.xz:k.x>k.y?i.w.zy:i.w.xy;half grain=SAMPLE_TEXTURE2D(_CR_GrainMap,sampler_CR_GrainMap,q*.23).r*.6h+SAMPLE_TEXTURE2D(_CR_GrainMap,sampler_CR_GrainMap,q*.043).r*.4h;c*=lerp(1.0h,0.66h+0.68h*grain,_Grain);
                half ao=i.ao;half grad=lerp(0.72h,1.0h,saturate(i.w.y*0.3h+saturate(n.y)));
                half3 o=c*(i.af.rgb*grad*ao+lerp(0.11h,0.0h,ao)*l.color+l.color*(lit*(0.45h+0.55h*ao)+CRCaustics(i.w,n.y)*(0.35h+0.65h*lit)))+l.color*pow(saturate(dot(n,h)),40)*_Gloss*lit;
                o+=(_Rim+0.12h)*pow(1-saturate(dot(n,view)),3)*(i.af.rgb+l.color*0.4h);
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
            float4 v(A i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);float4 p=TransformWorldToHClip(ApplyShadowBias(CRMove(i.p.xyz),TransformObjectToWorldNormal(i.n),_LightDirection));return ApplyShadowClamping(p);}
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
            float4 v(A i):SV_POSITION{UNITY_SETUP_INSTANCE_ID(i);return TransformWorldToHClip(CRBend(CRMove(i.p.xyz)));}
            half4 f(float4 p:SV_POSITION):SV_Target{return p.z;}
            ENDHLSL
        }
    }
}
