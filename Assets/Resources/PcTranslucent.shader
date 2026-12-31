Shader "Roadster/PC Feathered Overlay"
{
    Properties
    {
        _BaseMap ("Soft opacity map", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Attributes { float4 p : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.p = TransformObjectToHClip(input.p.xyz);
                output.uv = input.uv;
                output.color = input.color * _Tint;
                output.fog = ComputeFogFactor(output.p.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * input.color;
                return half4(MixFog(color.rgb, input.fog), color.a);
            }
            ENDHLSL
        }
    }
}
