Shader "Roadster/Scenic Clouds"
{
    Properties
    {
        _CloudTint ("Cloud tint", Color) = (0.83, 0.87, 0.92, 1)
        _Cover ("Cloud cover", Range(0, 1)) = .2
        _Wind ("Wind distance", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _CloudTint;
                float _Cover, _Wind;
            CBUFFER_END
            struct Input { float4 positionOS : POSITION; };
            struct Varying { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };
            Varying Vert(Input input)
            {
                Varying o;
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                return o;
            }
            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .11369));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }
            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition), f = frac(samplePosition);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }
            half4 Frag(Varying input) : SV_Target
            {
                float2 p = (input.world.xz + float2(-_Wind, -_Wind * .27)) / 95;
                float field = Noise(p) * .59 + Noise(p * 2.1) * .28 + Noise(p * 4.4) * .13;
                float edge = lerp(.73, .29, _Cover);
                float distanceFade = 1 - smoothstep(290, 650, distance(_WorldSpaceCameraPos.xz, input.world.xz));
                float opacity = smoothstep(edge - .06, edge + .17, field) * distanceFade * .88;
                return half4(_CloudTint.rgb * lerp(.69, 1.09, field), opacity);
            }
            ENDHLSL
        }
    }
}
