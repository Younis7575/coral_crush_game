#ifndef CR_COMMON
#define CR_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST; half4 _Tint; half _GlowDay; half _GlowNight; half _Rim; half _Gloss;
CBUFFER_END
float _CR_Night; float4 _CR_Curve;
// Bends the world away from the camera, which gives the track its rolling horizon.
float3 CRBend(float3 p){ float d=max(0,p.z-_WorldSpaceCameraPos.z-6.0); p.xy+=_CR_Curve.xy*d*d; return p; }
#endif
