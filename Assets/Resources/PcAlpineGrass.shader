Shader "Roadster/PC Alpine Grass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half3 shade : COLOR; half fog : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                half blade = saturate(input.positionOS.y * 2.8);
                half gust = sin(world.x * .22 + world.z * .30 + _Time.y * 1.6) * .67 +
                    sin(world.x * .73 - world.z * .44 + _Time.y * 2.8) * .33;
                world.xz += float2(.16, .085) * gust * blade * blade;
                half variety = .5 + .5 * sin(world.x * .84 + sin(world.z * 1.32) * 2.8);
                half3 tips = lerp(half3(.10, .19, .048), half3(.24, .23, .086), smoothstep(.71, 1, variety));
                half3 green = lerp(half3(.041, .071, .022), tips, blade);
                Light sun = GetMainLight();
                output.shade = green * (.71 + .41 * variety) * (.43 + saturate(sun.color) * .66);
                output.positionCS = TransformWorldToHClip(world);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return half4(MixFog(input.shade, input.fog), 1); }
            ENDHLSL
        }
    }
}
