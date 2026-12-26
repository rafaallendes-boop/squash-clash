Shader "SquashClash/Silhouette"
{
    // The players' own meshes flattened onto the floor of the court (y = 0): their silhouette (spec 2026-12-25-titan-motion). It is a second material
    // on each part of a player, after every body, so the renderer draws all of them together. The stencil darkens each pixel once, however many parts
    // of however many players cover it. AthleteLight writes the values of each court. No realtime lights, shadow maps or keywords.
    Properties
    {
        _CastColor ("Colour (a = strength)", Color) = (0,0,0,0)
        _CastLean ("Where it falls: metres across and toward the camera per metre of height", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+100" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex Flatten
            #pragma fragment Dark
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _CastColor;
                float4 _CastLean;
            CBUFFER_END
            float4 Flatten(float4 positionOS : POSITION) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(positionOS.xyz);
                p.xz += _CastLean.xy * max(0, p.y);
                p.y = .004; // over the lines, which lie a millimetre above the boards
                return TransformWorldToHClip(p);
            }
            half4 Dark() : SV_Target { return _CastColor; }
            ENDHLSL
        }
    }
}
