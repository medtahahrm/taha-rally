Shader "Rally/Stars"
{
    Properties { _Bright("Brightness", Float) = 1 }
    SubShader { Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" } Pass { Blend One One ZWrite Off Cull Off
        HLSLPROGRAM
        #pragma vertex v
        #pragma fragment f
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Bright; CBUFFER_END
        struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
        V v(A i) { V o; float3 w = i.p.xyz + _WorldSpaceCameraPos; o.p = TransformWorldToHClip(w); o.uv = i.uv * 2 - 1; o.c = i.c * (.8 + .2 * sin(_Time.y * 3 + i.p.x)); return o; }
        half4 f(V i) : SV_Target { float a = saturate(1 - length(i.uv)); return half4(i.c.rgb * a * a * _Bright, 1); }
        ENDHLSL } }
}
