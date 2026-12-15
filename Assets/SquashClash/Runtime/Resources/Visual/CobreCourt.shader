Shader "SquashClash/CobreCourt"
{
    Properties
    {
        _BaseMap ("Court atlas", 2D) = "white" {}
        [HideInInspector] _CrowdMotion ("Crowd motion", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _CrowdMotion;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float4 crowd : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            float3 MoveSpectator(float3 position, float4 crowd)
            {
                if (crowd.x == 0 || _CrowdMotion.w == 0) return position;
                float phase = abs(crowd.x);
                float breath = sin(_CrowdMotion.x * 3.141593 + phase * 6.283185);
                position.y += breath * .007 * crowd.y;
                if (_CrowdMotion.y == 0) return position;

                float age = _CrowdMotion.z - phase * .46;
                float joins = smoothstep(phase - .04, phase + .04, _CrowdMotion.y);
                float rise = smoothstep(0, .29, age) * joins * smoothstep(0, 1, _CrowdMotion.w);
                position.y += rise * (.29 * crowd.y + (.31 + phase * .14) * crowd.w);

                float claps = .5 + .5 * sin(age * (17 + phase * 10) + phase * 6.283185);
                float energy = 1 - smoothstep(1.25, 2.65, age);
                float hand = rise * crowd.z * (.045 + .13 * claps * energy);
                if (crowd.x > 0) position.x -= hand;
                else position.z -= hand;
                return position;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(MoveSpectator(input.positionOS.xyz, input.crowd));
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return input.color * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
            }
            ENDHLSL
        }
    }
}
