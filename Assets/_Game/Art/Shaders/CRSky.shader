Shader "CoralRush/Sky"
{
    Properties { _TopColor("Top",Color)=(.2,.5,.9,1) _HorizonColor("Horizon",Color)=(1,.8,.6,1) _BottomColor("Bottom",Color)=(.5,.5,.5,1) _SunColor("Sun",Color)=(1,.9,.7,1) _Stars("Stars",Range(0,1))=0 _Clouds("Clouds",Range(0,1))=.5 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _TopColor,_HorizonColor,_BottomColor,_SunColor; half _Stars,_Clouds;
            CBUFFER_END
            struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
            V v(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
            float hash(float2 p){p=frac(p*float2(123.34,456.21));p+=dot(p,p+45.32);return frac(p.x*p.y);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            half4 f(V i):SV_Target
            {
                float3 d=normalize(i.d); half h=saturate(d.y);
                half3 c=lerp(_HorizonColor.rgb,_TopColor.rgb,1-pow(1-h,2.6)); c=lerp(c,_BottomColor.rgb,saturate(-d.y*6));
                // The disc sits ahead of the runner so every theme gets a focal point.
                float s=dot(d,normalize(float3(0.24,0.36,1))); c+=_SunColor.rgb*(smoothstep(.9974,.9981,s)*.85+pow(saturate(s),60)*.24);
                if(d.y>.02)
                {
                    float2 q=d.xz/(d.y+.16);
                    float n=noise(q*1.1+_Time.y*.012)*.62+noise(q*2.7+3)*.38;
                    half cl=smoothstep(.56,.70,n)*_Clouds*saturate(d.y*5); c=lerp(c,lerp(_HorizonColor.rgb,1,.55)*(1-.72*_Stars),cl*.75);
                    float2 sp=q*26; float r=hash(floor(sp)); c+=_Stars*step(.965,r)*smoothstep(.16,.02,length(frac(sp)-.5))*(.6+.4*sin(_Time.y*2+r*90))*(1-cl);
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
