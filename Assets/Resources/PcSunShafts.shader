Shader "Roadster/PC Atmospheric Shafts"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One One
            ColorMask RGB
            Cull Off
            ZTest Always
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _RoadsterSunScreen;
            half4 _RoadsterShaftColor;
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 ray = _RoadsterSunScreen.xy - uv;
                half fade = saturate(1 - length(ray * half2(1.44, 1)) * 2.05);
                if (fade < .02 || _RoadsterSunScreen.z < .001) return 0;
                half sky = 0;
                for (int i = 1; i <= 6; i++)
                {
                    float depth = SampleSceneDepth(uv + ray * i * .113);
                    #if UNITY_REVERSED_Z
                        sky += 1 - smoothstep(.00018, .0036, depth);
                    #else
                        sky += smoothstep(.9964, .99982, depth);
                    #endif
                }
                return half4(_RoadsterShaftColor.rgb * sky * fade * fade * _RoadsterSunScreen.z * .1667, 0);
            }
            ENDHLSL
        }
    }
}
