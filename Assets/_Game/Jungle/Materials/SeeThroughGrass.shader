// The grass around a player who hides in it. It stays as high as it is, and that player sees
// through the middle of the screen, because some pixels are left out. All blades leave out the
// same pixels, so any number of them behind each other hides equally little.
Shader "JetpackShooter/See-through Grass"
{
    Properties
    {
        [MainTexture] _BaseMap("Colors", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Middle("Left in the middle of the screen", Range(0, 1)) = 0.12
        _Edge("Left at the edges", Range(0, 1)) = 0.75
        [HideInInspector] _Smoothness("Smoothness", Range(0, 1)) = 0
        [HideInInspector] _Metallic("Metallic", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "SimpleLit" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Middle, _Edge, _Smoothness, _Metallic;
            CBUFFER_END

            // From 0, all there, to 1. Only one patch at a time uses this shader.
            half _GrassSeeThrough;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float2 fromMiddle = input.positionCS.xy / _ScaledScreenParams.xy - 0.5;
                fromMiddle.x *= _ScaledScreenParams.x / _ScaledScreenParams.y;
                half left = lerp(_Middle, _Edge, smoothstep(0.2, 0.75, length(fromMiddle)));
                clip(lerp(1.0, left, _GrassSeeThrough) - InterleavedGradientNoise(input.positionCS.xy, 0));

                half3 normal = normalize(input.normalWS) * (isFront ? 1 : -1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                color *= SampleSH(normal) + sun.color * (saturate(dot(normal, sun.direction)) * sun.shadowAttenuation * sun.distanceAttenuation);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
