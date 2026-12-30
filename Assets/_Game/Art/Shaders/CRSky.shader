Shader "CoralRush/Sky"
{
    Properties { _TopColor("Surface",Color)=(.4,.9,1,1) _HorizonColor("Water",Color)=(.05,.5,.7,1) _BottomColor("Depth",Color)=(0,.1,.2,1) _SunColor("Sun",Color)=(1,.95,.8,1) _Surface("Surface light",Range(0,1))=.5 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _TopColor,_HorizonColor,_BottomColor,_SunColor; half _Surface;
            CBUFFER_END
            TEXTURE2D(_CR_CausticMap); SAMPLER(sampler_CR_CausticMap);
            struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
            V v(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
            half4 f(V i):SV_Target
            {
                float3 d=normalize(i.d); half h=saturate(d.y); half3 c=lerp(_HorizonColor.rgb,_TopColor.rgb,smoothstep(.02,.85,h)); c=lerp(c,_BottomColor.rgb,saturate(-d.y*3));
                float s=saturate(dot(d,normalize(float3(.18,.62,1)))); c+=_SunColor.rgb*(pow(s,9)*.30+pow(s,60)*.45)*_Surface;
                if(d.y>.12)
                {
                    float2 q=d.xz/d.y; half a=SAMPLE_TEXTURE2D(_CR_CausticMap,sampler_CR_CausticMap,q*.16+_Time.y*.006).r,b=SAMPLE_TEXTURE2D(_CR_CausticMap,sampler_CR_CausticMap,q*.23-_Time.y*.008).r;
                    c+=_SunColor.rgb*min(a,b)*_Surface*smoothstep(.12,.7,d.y)*.9;
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
