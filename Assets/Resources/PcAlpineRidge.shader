Shader "Roadster/PC Alpine Ridge"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 color : COLOR;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.fog = ComputeFogFactor(output.position.z);
                output.color = input.color;
                return output;
            }
            half RockGrain(float2 xy)
            {
                float2 tile = floor(xy);
                half2 blend = frac(xy);
                blend = blend * blend * (3 - 2 * blend);
                float4 corners = dot(tile, float2(.1031, .13787)) + float4(0, .1031, .13787, .24097);
                corners = frac(corners * 1.923);
                half4 value = frac(corners * (corners + 19.19) * 13.73);
                return lerp(lerp(value.x, value.y, blend.x), lerp(value.z, value.w, blend.x), blend.y);
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                Light main = GetMainLight();
                half direct = saturate(dot(normal, main.direction));
                float2 plane = float2(input.world.x + input.world.z * .68, input.world.y + input.world.z * .23);
                half broad = RockGrain(plane * .31);
                half grain = RockGrain(plane * 1.17 + 9.37);
                half rockDetail = .79 + broad * .31 + (grain - .5) * .16;
                half3 indirect = max(half3(.17, .19, .22), SampleSH(normal));
                half3 color = input.color.rgb * rockDetail * (indirect + main.color * direct * .79);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
