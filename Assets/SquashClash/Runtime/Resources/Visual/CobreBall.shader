Shader "SquashClash/CobreBall"
{
    Properties
    {
        _Scale ("Visual aid", Float) = 1
    }
    SubShader
    {
        // A legibility marker anchored to the centre of the real ball. Draw over
        // the players even when their racquet or body crosses the flight path.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Scale;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half2 local : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 center = TransformObjectToHClip(float3(0, 0, 0));
                float diameter = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float projected = .5 * diameter * abs(UNITY_MATRIX_P._m11);
                // At full distance aim for a diameter of at least 0.95% of the
                // viewport's height, including the ink outline (about 6 pt on SE).
                float extent = max(projected, center.w * .0095 * _Scale);
                float2 local = input.uv * 2 - 1;
                center.xy += local * extent * float2(_ScaledScreenParams.y / _ScaledScreenParams.x, _ProjectionParams.x);
                output.positionCS = center;
                output.local = local;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half2 p = input.local;
                half radius = length(p);
                half feather = clamp(fwidth(radius) * .5, .035, .15);
                half3 citron = lerp(half3(.69,.85,.03), half3(.98,1,.28), saturate(.72 + .8 * p.y));
                half gleam = 1 - smoothstep(.09, .25, length(p - half2(.17, .28)));
                half3 ink = half3(.064, .047, .086);
                half3 color = lerp(citron + gleam * half3(.2,.2,.68), ink, smoothstep(.64 - feather, .64 + feather, radius));
                return half4(color, 1 - smoothstep(.89 - feather, .89 + feather, radius));
            }
            ENDHLSL
        }
    }
}
