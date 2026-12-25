Shader "SquashClash/Toon"
{
    // Art-pass shader: vertex colour x base colour with a fixed two-tone light and a soft rim.
    // The players' light per court (AthleteLight) adds a half tone, a back light with a direction, light from the floor, darker feet and a highlight
    // on the vertices with alpha under 1. AthleteLight.Lit is the same arithmetic. The defaults leave all of it out: the ball never sets them.
    // A second pass flattens the players' own meshes onto the floor of the court (y = 0): their silhouette. No realtime lights, shadow maps or keywords.
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1)
        _BaseMap ("Texture", 2D) = "white" {}
        _ShadeColor ("Shade", Color) = (0.60,0.64,0.80,1)
        _RimColor ("Rim (a = strength)", Color) = (1,1,1,0.25)
        _LightDir ("Light direction (world, toward light)", Vector) = (-0.3,0.8,0.52,0)
        _HalfColor ("Half tone", Color) = (1,1,1,1)
        _HalfRange ("Half tone opens into light (from, to on N.L)", Vector) = (0.1,0.3,0,0)
        _RimDir ("Back light direction (w = how much it counts)", Vector) = (0,1,0,0)
        _BounceColor ("Floor light (a = strength)", Color) = (0,0,0,0)
        _GroundShade ("Darker feet (strength, height)", Vector) = (0,0.3,0,0)
        _GlossColor ("Highlight (a = strength)", Color) = (0,0,0,0)
        _CastColor ("Silhouette on the floor (a = strength)", Color) = (0,0,0,0)
        _CastLean ("Where it falls: metres across and toward the camera per metre of height", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _ShadeColor;
            half4 _RimColor;
            float4 _LightDir;
            half4 _HalfColor;
            float4 _HalfRange;
            float4 _RimDir;
            half4 _BounceColor;
            float4 _GroundShade;
            half4 _GlossColor;
            half4 _CastColor;
            float4 _CastLean;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half3 viewWS : TEXCOORD2; float height : TEXCOORD3; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = input.color * _BaseColor;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positionWS);
                output.height = positionWS.y;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 toKey = normalize(_LightDir.xyz), toEye = normalize(input.viewWS);
                half facing = dot(n, toKey);
                half lit = smoothstep(-0.06, 0.10, facing);
                half3 base = input.color.rgb * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 open = lerp(_HalfColor.rgb, half3(1,1,1), smoothstep(_HalfRange.x, _HalfRange.y, facing));
                half3 tone = lerp(_ShadeColor.rgb, open, lit) + _BounceColor.rgb * (_BounceColor.a * saturate(-n.y));
                half3 c = base * tone * (1 - _GroundShade.x * (1 - smoothstep(0, _GroundShade.y, input.height)));
                half rim = 1 - saturate(dot(n, toEye));
                half back = lerp(1, smoothstep(0, 0.6, dot(n, normalize(_RimDir.xyz))), _RimDir.w);
                c = lerp(c, _RimColor.rgb, rim * rim * rim * _RimColor.a * back);
                c += _GlossColor.rgb * (_GlossColor.a * (1 - input.color.a) * pow(saturate(dot(n, normalize(toKey + toEye))), 28));
                return half4(c, 1);
            }
            ENDHLSL
        }
        // The silhouette on the floor. The stencil darkens each pixel once, however many parts of however many players cover it. It needs the floor
        // already drawn under it: AthleteLight puts the players' material after the court.
        Pass
        {
            Name "Silhouette"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex Flatten
            #pragma fragment Dark
            float4 Flatten(float4 positionOS : POSITION) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(positionOS.xyz);
                p.xz += _CastLean.xy * max(0, p.y);
                p.y = .004; // over the lines, which lie a millimetre above the boards
                // The ball and the portraits have no strength: their triangles collapse and nothing is drawn.
                return _CastColor.a > 0 ? TransformWorldToHClip(p) : float4(0, 0, 0, 1);
            }
            half4 Dark() : SV_Target { return _CastColor; }
            ENDHLSL
        }
    }
}
