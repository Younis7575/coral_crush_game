#ifndef CR_COMMON
#define CR_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST; half4 _Tint; float4 _Motion; half _GlowDay; half _GlowNight; half _Rim; half _Gloss; half _Grain;
CBUFFER_END
float _CR_Night; float4 _CR_Curve; half _CR_Caustics; TEXTURE2D(_CR_CausticMap); SAMPLER(sampler_CR_CausticMap); TEXTURE2D(_CR_GrainMap); SAMPLER(sampler_CR_GrainMap);
// Bends the world away from the camera, which gives the track its rolling horizon.
float3 CRBend(float3 p){ float d=max(0,p.z-_WorldSpaceCameraPos.z-14.0); p.xy+=_CR_Curve.xy*d*d; return p; }
// _Motion: x swimming tail, y jellyfish pulse, z ray wings, w plants swaying in the current.
float3 CRMove(float3 o)
{
    float3 root=float3(UNITY_MATRIX_M._m03,UNITY_MATRIX_M._m13,UNITY_MATRIX_M._m23); float t=_Time.y,phase=dot(root,float3(1.7,.6,.31)),pulse=sin(t*2.6+phase+o.y*1.6);
    o.x+=sin(t*7+phase-o.z*2.2)*_Motion.x*saturate(.35-o.z*.55); o.xz*=1+pulse*_Motion.y; o.y+=sin(t*2.4+phase-abs(o.x)*1.1)*_Motion.z*o.x*o.x;
    float3 w=TransformObjectToWorld(o); float h=max(0,o.y); h=min(h*h*.12+h*.1,1.1)*_Motion.w; w.x+=sin(t*1.25+w.z*.55+w.x*.2)*h; w.z+=cos(t*.95+w.x*.6)*h*.6; return w;
}
// Moving light pattern of the water surface, projected from above.
half CRCaustics(float3 w,half up)
{
    float2 q=w.xz*.115+w.y*.05; half a=SAMPLE_TEXTURE2D(_CR_CausticMap,sampler_CR_CausticMap,q+_Time.y*float2(.021,.013)).r,b=SAMPLE_TEXTURE2D(_CR_CausticMap,sampler_CR_CausticMap,q*1.37-_Time.y*float2(.017,.023)).r;
    return min(a,b)*_CR_Caustics*saturate(up*.75h+.25h);
}
#endif
