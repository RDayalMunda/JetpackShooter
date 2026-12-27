// See-through in the middle and brighter towards the edge, like a soap bubble.
Shader "Jetpack Shooter/Bubble"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.2, 0.55, 1, 0.22)
        _RimColor ("Edge", Color) = (0.6, 0.9, 1, 0.9)
        _RimPower ("Edge sharpness", Range(0.5, 6)) = 2.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 toCamera : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                float3 world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.toCamera = GetWorldSpaceViewDir(world);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half facing = saturate(dot(normalize(input.normal), normalize(input.toCamera)));
                return lerp(_BaseColor, _RimColor, pow(1 - facing, _RimPower));
            }
            ENDHLSL
        }
    }
}
