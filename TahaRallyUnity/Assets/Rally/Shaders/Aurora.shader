Shader "Rally/Aurora"
{
    Properties { _Bright("Brightness", Float) = 1 }
    SubShader { Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-99" "RenderType" = "Transparent" } Pass { Blend One One ZWrite Off Cull Off
        HLSLPROGRAM
        #pragma vertex v
        #pragma fragment f
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Bright; CBUFFER_END
        struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        float h1(float x) { return frac(sin(x * 127.1) * 43758.5); }
        float n1(float x) { float i = floor(x), k = frac(x); k = k * k * (3 - 2 * k); return lerp(h1(i), h1(i + 1), k); }
        // uv.x runs along the curtain (about 0..1, plus 10 for each curtain), uv.y from its lower edge to the top
        V v(A i) { V o; float t = _Time.y, x = i.uv.x; float3 w = i.p.xyz; float2 s = normalize(w.xz); w.xz += s * (sin(x * 9 + t * .17) * 45 + sin(x * 23 - t * .26) * 18); w.y += sin(x * 6 + t * .13) * 26; o.p = TransformWorldToHClip(w + _WorldSpaceCameraPos); o.uv = i.uv; return o; }
        half4 f(V i) : SV_Target
        {
            float t = _Time.y, x = i.uv.x, y = i.uv.y, k = frac(x / 10) * 10; float rays = .35 + 1.1 * n1(x * 34 + t * .30) * n1(x * 95 - t * .55) + .5 * n1(x * 11 - t * .12), patchy = smoothstep(.18, .75, n1(x * 4.2 + t * .05));
            float a = smoothstep(0, .07, y) * pow(saturate(1 - y), 1.7) * rays * patchy * smoothstep(0, .12, k) * smoothstep(1, .88, k); float3 c = lerp(float3(.10, 1, .42), float3(.42, .16, .85), smoothstep(.20, .75, y)); return half4(c * a * _Bright, 1);
        }
        ENDHLSL } }
}
