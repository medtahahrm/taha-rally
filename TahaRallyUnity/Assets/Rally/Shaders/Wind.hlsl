#ifndef RALLY_WIND_INCLUDED
#define RALLY_WIND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// Wind for trees, grass and ferns. Two unused Lit settings carry the strengths, so batching still works:
// _DetailAlbedoMapScale = leaf flutter (grows away from the trunk), _DetailNormalMapScale = bending of low plants.
float3 RallyWindWS(float3 p)
{
    float3 w = TransformObjectToWorld(p), o = TransformObjectToWorld(float3(0, 0, 0)); float h = max(w.y - o.y, 0), r = length(w.xz - o.xz), t = _Time.y;
    float ph = o.x * .11 + o.z * .07, gust = .55 + .45 * sin(t * .43 + ph * .35) * sin(t * .19 + ph * .2);
    float2 dir = float2(.83, .55); float bend = h * h * .0011 * gust * (1 + .45 * sin(t * 1.25 + ph)) + min(h, 1.2) * _DetailNormalMapScale * gust * (.5 + .5 * sin(t * 2.6 + ph * 5));
    float fl = _DetailAlbedoMapScale * r * (.5 + gust); float a = dot(w, float3(1.7, 2.3, 1.9));
    w.xz += dir * bend + float2(sin(t * 3.1 + a), cos(t * 2.7 + a * 1.3)) * fl * .6; w.y += sin(t * 2.3 + a * .8) * fl; return w;
}
VertexPositionInputs RallyPositionInputs(float3 p) { return GetVertexPositionInputs(TransformWorldToObject(RallyWindWS(p))); }
float4 RallyClip(float3 p) { return TransformWorldToHClip(RallyWindWS(p)); }
// winter: _Parallax (unused by Lit without a height map) says how much snow lies on the upward and windward sides
half RallySnow(InputData i, half3 albedo)
{
    if (_Parallax < .1) return 0; float3 q = i.positionWS; half n = sin(q.x * 3.1 + q.z * 1.7) * sin(q.y * 2.7 + q.z * 2.3);
#ifdef _ALPHATEST_ON
    return smoothstep(.30, .80, i.normalWS.y * .75 + n * .22 + dot(albedo, .33) * .9 + _Parallax - 1);
#else
    return smoothstep(.38, .62, dot(i.normalWS, float3(.40, .80, .25)) + n * .14 + _Parallax - 1);
#endif
}
// sunlight shining through leaves when looking towards the sun
URP_LIGHT_ACCUM4 RallyLeafLight(InputData i, SurfaceData s, bool a, bool b, bool c, bool d, bool e, bool f, bool g)
{
    half snow = RallySnow(i, s.albedo); s.albedo = lerp(s.albedo, half3(.78, .83, .90), snow);
    URP_LIGHT_ACCUM4 col = UniversalFragmentPBR(i, s, a, b, c, d, e, f, g);
#ifdef _ALPHATEST_ON
    Light l = GetMainLight(i.shadowCoord, e, f); float back = saturate(dot(i.viewDirectionWS, -l.direction)); 
    col.rgb += s.albedo * half3(1.05, 1.1, .55) * l.color * l.shadowAttenuation * (.05 + .75 * back * back * back) * s.occlusion * (1 - snow);
#endif
    return col;
}
#define GetVertexPositionInputs RallyPositionInputs
#define TransformObjectToHClip RallyClip
#define UniversalFragmentPBR RallyLeafLight
#ifdef RALLY_SHADOW
#define TransformObjectToWorld RallyWindWS
#endif
#endif
