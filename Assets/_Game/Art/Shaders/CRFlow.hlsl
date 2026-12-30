#ifndef CR_FLOW
#define CR_FLOW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Tint; half _Lane;
CBUFFER_END
half _CR_Flow; float4 _CR_Curve;
struct A{float4 p:POSITION;};
struct V{float4 p:SV_POSITION;float3 o:TEXCOORD0;float z:TEXCOORD1;};
V v(A i){V o;float3 w=TransformObjectToWorld(i.p.xyz);o.o=i.p.xyz;o.z=w.z;float d=max(0,w.z-_WorldSpaceCameraPos.z-14.0);w.xy+=_CR_Curve.xy*d*d;o.p=TransformWorldToHClip(w);return o;}
half stripe(float a,float z,float n,float speed,float len)
{
    float k=floor(a*n),h=frac(sin(k*91.7)*437.5),x=abs(frac(a*n)-.5)*2,s=frac((z+_Time.y*speed*(.7+h*.6))/len+h*7);
    return smoothstep(.75,0,x)*smoothstep(0,.25,s)*smoothstep(.75,.3,s)*step(.35,h);
}
half4 f(V i):SV_Target
{
    if(_Lane>.5h)
    {
        float x=abs(i.o.x)/1.05,edge=smoothstep(.8,.97,x),arrow=smoothstep(.42,.5,frac((i.o.z*.5+x*.75)-_Time.y*3.2))*smoothstep(1,.9,x);
        half pulse=.65h+.35h*sin(_Time.y*18),end=saturate(i.o.z*.3)*saturate((36-i.o.z)*.07);
        half k=saturate((.55h+edge*.6h+arrow*.45h)*pulse)*end;return half4(_Tint.rgb*(.9h+arrow*.25h)*k,k*.9h);
    }
    float a=atan2(i.o.y,i.o.x)/6.28318+.5; half s=stripe(a,i.o.z,34,34,30)+stripe(a+.013,i.o.z,61,52,17)*.7h;
    half fade=saturate((i.o.z-8)*.05)*saturate((99-i.o.z)*.02);
    return half4((_Tint.rgb*s*.55h+_Tint.rgb*.05h)*fade*_CR_Flow,0);
}
#endif
