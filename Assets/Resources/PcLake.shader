Shader "Roadster/PC Lake"
{
    Properties
    {
        _Shore ("Shallow water", Color) = (.22, .56, .48, 1)
        _Deep ("Deep water", Color) = (.026, .29, .35, 1)
        _Ripple ("Ripple strength", Range(0, 1)) = .28
        _RippleMap ("Ripple normals", 2D) = "bump" {}
        _LakeCube ("Brienz reflection", Cube) = "" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Name "Lake surface"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile_local_fragment _ ROADSTER_WATER_DEPTH
            #pragma multi_compile_local_fragment _ ROADSTER_WATER_REFRACTION
            #pragma multi_compile_local_fragment _ ROADSTER_LAKE_PROBE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_RippleMap);
            SAMPLER(sampler_RippleMap);
            TEXTURECUBE(_LakeCube);
            SAMPLER(sampler_LakeCube);

            CBUFFER_START(UnityPerMaterial)
                half4 _Shore, _Deep;
                half _Ripple;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half fog : TEXCOORD1;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.world);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.world.xz;
                float time = _Time.y;
                float2 broadUV = uv * float2(.124, .163) + time * float2(.033, .019);
                float2 crossWind = float2(uv.x * .39 + uv.y * .16, uv.y * .42 - uv.x * .12);
                half2 swell = SAMPLE_TEXTURE2D(_RippleMap, sampler_RippleMap, broadUV).rg * 2 - 1;
                half2 ripple = SAMPLE_TEXTURE2D(_RippleMap, sampler_RippleMap,
                    crossWind + time * float2(-.061, .076)).rg * 2 - 1;
                half shoreWaves = sin(dot(uv, float2(.67, .43)) - time * 1.3) * .023;
                half2 slope = (swell * .88 + ripple * .48) * _Ripple + half2(shoreWaves, -shoreWaves * .5);
                half3 normal = normalize(half3(slope.x, 1, slope.y));
                half3 view = GetWorldSpaceNormalizeViewDir(input.world);
                half3 reflection = reflect(-view, normal);
                half fresnel = .024 + .95 * Pow4(1 - saturate(dot(view, normal)));
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float surface = -TransformWorldToView(input.world).z;
                half waterMeters = max(0, (1 - length(uv / float2(94, 77))) * 9);
                #if defined(ROADSTER_WATER_DEPTH)
                    float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                    half vertical = saturate(abs(view.y) / max(.24, abs(TransformWorldToViewDir(view).z)));
                    waterMeters = clamp((behind - surface) * vertical, 0, 22);
                #endif
                half depth = 1 - exp2(-waterMeters * .55);
                #if defined(ROADSTER_LAKE_PROBE)
                    half3 environment = SAMPLE_TEXTURECUBE_LOD(_LakeCube, sampler_LakeCube, reflection, 1.2).rgb;
                #else
                    half3 environment = GlossyEnvironmentReflection(reflection, input.world, .21, 1, screen);
                #endif
                Light sun = GetMainLight();
                half sheen = pow(saturate(dot(normalize(sun.direction + view), normal)), 128) * .85;
                half3 body = lerp(_Shore.rgb, _Deep.rgb, depth) * (.53 + min(sun.color, 1.15) * .46);
                half edges = (1 - smoothstep(.08, .72, waterMeters)) * smoothstep(.04, .20, waterMeters);
                half foam = edges * smoothstep(.16, .50, ripple.x + swell.y * .38) * .20;
                half opacity = saturate(.22 + depth * .72);
                half3 color = lerp(body, environment, fresnel) + sun.color * (sheen + foam);
                #if defined(ROADSTER_WATER_REFRACTION)
                    float2 distorted = saturate(screen + slope * (1 - depth) * .040);
                    float refractedDepth = LinearEyeDepth(SampleSceneDepth(distorted), _ZBufferParams);
                    half3 bed = SampleSceneColor(refractedDepth > surface + .10 ? distorted : screen);
                    half3 waterColor = lerp(bed * half3(.77, .93, .91), MixFog(body, input.fog), opacity);
                    return half4(lerp(waterColor, MixFog(environment, input.fog), fresnel) + sun.color * (sheen + foam), 1);
                #else
                    return half4(MixFog(color, input.fog), saturate(opacity + fresnel * .68));
                #endif
            }
            ENDHLSL
        }
    }
}
