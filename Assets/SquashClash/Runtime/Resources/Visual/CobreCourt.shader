Shader "SquashClash/CobreCourt"
{
    Properties
    {
        _BaseMap ("Court atlas", 2D) = "white" {}
        [HideInInspector] _CrowdMotion ("Crowd motion", Vector) = (0,0,0,0)
        [HideInInspector] _ArenaSize ("Width, height, depth, rig", Vector) = (0,0,0,0)
        [HideInInspector] _ArenaAccent ("Venue trim", Vector) = (0,0,0,0)
        [HideInInspector] _ArenaLamp ("Lamp tint", Vector) = (0,0,0,0)
        [HideInInspector] _ArenaCue ("Light, sweep, wave, participation", Vector) = (0,0,0,0)
        [HideInInspector] _FloorGlow ("Varnish: strength, tin height", Vector) = (0,0.48,0,0)
        [HideInInspector] _FloorWall ("Front wall patch", Vector) = (0,0,1,1)
        [HideInInspector] _FloorTin ("Tin patch", Vector) = (0,0,1,1)
        [HideInInspector] _FloorFigure0 ("Player 0 on the floor: x, z, strength", Vector) = (0,0,0,0)
        [HideInInspector] _FloorShirt0 ("Player 0 shirt", Vector) = (0,0,0,0)
        [HideInInspector] _FloorShorts0 ("Player 0 shorts", Vector) = (0,0,0,0)
        [HideInInspector] _FloorFigure1 ("Player 1 on the floor: x, z, strength", Vector) = (0,0,0,0)
        [HideInInspector] _FloorShirt1 ("Player 1 shirt", Vector) = (0,0,0,0)
        [HideInInspector] _FloorShorts1 ("Player 1 shorts", Vector) = (0,0,0,0)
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
                float4 _CrowdMotion, _ArenaSize, _ArenaAccent, _ArenaLamp, _ArenaCue;
                float4 _FloorGlow, _FloorWall, _FloorTin;
                float4 _FloorFigure0, _FloorShirt0, _FloorShorts0, _FloorFigure1, _FloorShirt1, _FloorShorts1;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float4 crowd : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 venue : TEXCOORD1;
            };

            // AX-1: the travelling light starts at high X (the viewer's left).
            float Wave(float x)
            {
                float crest = lerp(1.65, -1.65, _ArenaCue.y);
                return (1 - smoothstep(.05, .54, abs(x - crest))) * _ArenaCue.z;
            }

            float3 MoveSpectator(float3 position, float4 crowd, float wave)
            {
                if (crowd.x == 0 || _CrowdMotion.w == 0) return position;
                float phase = abs(crowd.x);
                float breath = sin(_CrowdMotion.x * 3.141593 + phase * 6.283185);
                position.y += breath * .007 * crowd.y;
                if (_CrowdMotion.y == 0) return position;

                float age = _CrowdMotion.z - phase * .46;
                float joins = smoothstep(phase - .04, phase + .04, max(_CrowdMotion.y, _ArenaCue.w));
                float rise = smoothstep(0, .29, age) * joins * smoothstep(0, 1, _CrowdMotion.w);
                position.y += rise * (.29 * crowd.y + (.31 + phase * .14) * crowd.w);
                position.y += wave * rise * (.15 * crowd.y + .23 * crowd.w);

                float claps = .5 + .5 * sin(age * (17 + phase * 10) + phase * 6.283185);
                float energy = 1 - smoothstep(1.25, 2.65, age);
                float hand = rise * crowd.z * (.045 + .13 * claps * energy - .12 * wave);
                if (crowd.x > 0) position.x -= hand;
                else position.z -= hand;
                return position;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 p = input.positionOS.xyz;
                float halfWidth = max(.01, _ArenaSize.x * .5);
                float x = (p.x - halfWidth) / halfWidth;
                float wave = Wave(x);
                output.positionCS = TransformObjectToHClip(MoveSpectator(p, input.crowd, wave));
                output.color = input.color;
                if (input.crowd.x != 0)
                {
                    // Edge light catches heads, shoulders and hands, leaving the steps in shadow.
                    float rim = input.crowd.y * (.055 + .13 * _ArenaCue.x + .24 * wave);
                    output.color.rgb += rim * lerp(_ArenaAccent.rgb, _ArenaLamp.rgb, input.crowd.w);
                }
                output.uv = input.uv;
                output.venue = float3(x, p.y - _ArenaSize.y, p.z);
                return output;
            }

            // Project the skyline onto the plane of the real lamp housings. The pools
            // of light stay behind the lamps even from the off-centre replay seat.
            half3 SkyLight(float3 p)
            {
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float2 sky = float2((p.x + 1) * _ArenaSize.x * .5, p.y + _ArenaSize.y);
                float2 q = lerp(eye.xy, sky, (eye.z + 3.8) / max(.01, eye.z - p.z));
                q -= float2(_ArenaSize.x * .5, _ArenaSize.y);
                q.x = abs(q.x);
                if (_ArenaSize.w > 2.5) // Show Court: a long bar of LED fixtures on the gantry.
                    q = float2(max(0, q.x - 4.6), q.y - 4.43);
                else if (_ArenaSize.w > 1.5) // Barrio: two lengths of fluorescent tubing.
                    q = float2(max(0, q.x - 2.5), q.y - 3.25);
                else if (_ArenaSize.w > .5)
                    q -= float2(5.6, 5.65);
                else
                    q -= float2(4.6, 3.92);
                q.y *= 1.36;
                float halo = saturate(1 - dot(q, q) * .12);
                float streak = saturate(1 - abs(q.y) * 4) * saturate(1 - abs(q.x) * .24);
                return _ArenaLamp.rgb * (halo * halo * .23 + streak * .26) * (.68 + _ArenaCue.x);
            }

            float Luminous(float3 c)
            {
                float3 low = c / 12.92, high = pow(max(0, (c + .055) / 1.055), 2.4);
                return dot(lerp(high, low, step(c, .04045)), float3(.2126, .7152, .0722));
            }

            // A player on the varnish: the share of FloorReflection.Stain, over the light that comes from behind.
            float3 Body(float3 light, float3 p, float3 ray, float4 figure, float3 shirt, float3 shorts)
            {
                float run = max(1e-5, length(ray.xz));
                float2 way = ray.xz / run, to = figure.xy - p.xz;
                float along = dot(to, way), side = to.x * way.y - to.y * way.x;
                float off = length(float2(side, 2 * min(0, along))), height = ray.y / run * max(0, along);
                float share = figure.z * (1 - smoothstep(.08, .34, off)) * (1 - smoothstep(.05, 1.15, height));
                float3 kit = lerp(shorts, shirt, smoothstep(.6, .95, height));
                return lerp(light, kit * (.85 / (.15 + max(kit.r, max(kit.g, kit.b)))), share);
            }

            // The varnish of the Show Court. FloorReflection.cs is the same arithmetic, constant by constant, and holds the reasons.
            float3 Varnish(float3 paint, float3 p)
            {
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 look = normalize(p - eye);
                float3 ray = float3(look.x, max(1e-4, -look.y), min(-1e-4, look.z));
                float gloss = lerp(.24, .62, pow(max(0, 1 - ray.y), 3));
                float toFront = p.z / -ray.z, across = p.x + ray.x * toFront, height = ray.y * toFront;
                // Without mip selection: the coordinates jump at the tin and at the corners.
                bool tin = height < _FloorGlow.y;
                float2 at = saturate(float2(across / _ArenaSize.x, tin ? .02 : height / _ArenaSize.y));
                float4 patch = tin ? _FloorTin : _FloorWall;
                float3 wall = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, patch.xy + at * patch.zw, 0).rgb;
                wall *= (1 - smoothstep(.3, 2.5, height)) * smoothstep(0, .1, abs(height - _FloorGlow.y)) * (tin ? 2.7 : 1);
                float ahead = smoothstep(-.15, .15, across) * smoothstep(-.15, .15, _ArenaSize.x - across);
                float toSide = (ray.x > 0 ? _ArenaSize.x - p.x : p.x) / max(1e-4, abs(ray.x));
                float3 light = lerp(float3(.075, .125, .26) * (1 - smoothstep(.3, 2.5, ray.y * toSide)), wall, ahead);
                float toLamps = (p.z + 3.8) / -ray.z;
                float off = abs(ray.y * toLamps - _ArenaSize.y - 4.43) / 1.15;
                float aside = max(0, abs(p.x + ray.x * toLamps - _ArenaSize.x * .5) - 4.6);
                float band = saturate(1 - off * off) * saturate(1 - aside);
                float boards = smoothstep(.05, .19, dot(paint, 1.0 / 3));
                light += float3(.40, .45, .56) * (band * band * lerp(.35, 1, boards) * (.75 + .6 * _ArenaCue.x));
                light = Body(light, p, ray, _FloorFigure0, _FloorShirt0.rgb, _FloorShorts0.rgb);
                light = Body(light, p, ray, _FloorFigure1, _FloorShirt1.rgb, _FloorShorts1.rgb);
                light *= gloss;

                float bare = Luminous(paint);
                if (bare >= .12) return paint;
                float full = Luminous(paint + light);
                return paint + light * (full <= .12 ? 1 : (.12 - bare) / (full - bare));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = input.color * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 p = input.venue;
                float rear = p.z - _ArenaSize.z;
                if (p.z < -8)
                    color.rgb += SkyLight(p);
                else if (p.y >= 0 && (p.z <= 0 || abs(p.x) >= 1))
                {
                    // Crown rail and side returns. A line of inset bulbs above the court.
                    float rail = 1 - smoothstep(.025, .17, abs(p.y - .19));
                    float along = abs(p.x) + max(0, p.z) * .32;
                    float bulbs = 1 - smoothstep(.16, .4, abs(frac(along * 10) - .5));
                    float light = .22 + .49 * _ArenaCue.x + .6 * Wave(p.x);
                    color.rgb += rail * light * lerp(_ArenaAccent.rgb, _ArenaLamp.rgb, bulbs);
                }
                else if (rear > .01 && abs(p.x) < 1 && p.y < -_ArenaSize.y)
                {
                    // The sill reflects on the aisle beyond the rear glass. Segmented
                    // brass inlays taper to the centre; no light spills onto the parquet.
                    float falloff = saturate(1 - rear * .35);
                    float u = abs(p.x);
                    float lane = frac(u * 8);
                    float inset = smoothstep(.04, .13, lane) * (1 - smoothstep(.86, .96, lane));
                    float chevron = 1 - smoothstep(.018, .05, abs(rear - .83 - .24 * lane));
                    float glow = .13 + .25 * _ArenaCue.x + .48 * Wave(p.x);
                    color.rgb += _ArenaAccent.rgb * falloff * falloff * glow * (.35 + inset * (.6 + chevron * 3));
                }
                // Only the boards: the lines lie a millimetre above them, the aisle and the walls are outside.
                else if (_FloorGlow.x > .5 && abs(p.y + _ArenaSize.y) < .0005 && p.z > .001 && rear < 0 && abs(p.x) < 1)
                    color.rgb = Varnish(color.rgb, float3((p.x + 1) * _ArenaSize.x * .5, 0, p.z));
                return color;
            }
            ENDHLSL
        }
    }
}
