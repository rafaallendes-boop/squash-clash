Shader "SquashClash/Crowd"
{
    // Arena pass (12 dec): the stands, the spectators and the boards, in one unlit pass like Toon: vertex colour x atlas x a
    // fixed two-tone shade (vertex alpha 1 = self-lit, for the boards). No realtime lights, shadows or keywords.
    // The idle sway and the cheer run here from per-vertex data (TEXCOORD1 = phase, sway weight, arm flag, cheer weight;
    // TEXCOORD2 = the row's axis on the floor), with the same curves as SquashClash.Core.Court.CrowdMotion. The CPU only sets
    // _CrowdTime (it stops while the game is paused) and _Cheer once a frame.
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1)
        _BaseMap ("Atlas", 2D) = "white" {}
        _ShadeColor ("Shade", Color) = (0.58,0.62,0.78,1)
        _LightDir ("Light direction (world, toward light)", Vector) = (-0.3,0.8,0.52,0)
        _CrowdTime ("Crowd time (s)", Float) = 0
        _Cheer ("Cheer level", Float) = 0
        _SwayAmplitude ("Sway amplitude (m)", Float) = 0.05
        _CheerLift ("Cheer lift (m)", Float) = 0.3
        _ArmRaise ("Arm raise (m)", Float) = 0.8
        _CheerStagger ("Cheer stagger", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            // Raised arms turn their boxes inside out: both sides are drawn.
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half4 _ShadeColor;
                float4 _LightDir;
                float _CrowdTime;
                float _Cheer;
                float _SwayAmplitude;
                float _CheerLift;
                float _ArmRaise;
                float _CheerStagger;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 motion : TEXCOORD1;
                float2 along : TEXCOORD2;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 p = input.positionOS.xyz;
                float phase = input.motion.x;
                // CrowdMotion.Frequency and Sway.
                float frequency = (18.0 + floor(9.0 * frac(phase * 7.31))) / 64.0;
                float sway = sin((_CrowdTime * frequency + phase) * 6.28318530718) * _SwayAmplitude * input.motion.y;
                p.x += input.along.x * sway;
                p.z += input.along.y * sway;
                // CrowdMotion.Local: the body stands up, the hands go up on top of it.
                float local = saturate(_Cheer * (1.0 + _CheerStagger) - phase * _CheerStagger) * input.motion.w;
                p.y += local * (_CheerLift + _ArmRaise * input.motion.z);
                output.positionCS = TransformWorldToHClip(TransformObjectToWorld(p));
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half lit = smoothstep(-0.06, 0.10, dot(n, normalize(_LightDir.xyz)));
                half3 shade = lerp(lerp(_ShadeColor.rgb, half3(1, 1, 1), lit), half3(1, 1, 1), input.color.a);
                half3 base = input.color.rgb * _BaseColor.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                return half4(base * shade, 1);
            }
            ENDHLSL
        }
    }
}
