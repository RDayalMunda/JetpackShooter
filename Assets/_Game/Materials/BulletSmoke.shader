// Turns each piece of a bullet's path into a soft stripe that faces the camera, spreads and fades.
Shader "Jetpack Shooter/Bullet Smoke"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.72, 0.74, 0.77, 1)
        _Width ("Width in meters", Float) = 0.05
        _Spread ("Width at the end, compared to the start", Float) = 3
        _MinPixels ("Smallest width on the screen, in pixels", Float) = 2.5
        _NearFade ("Invisible and fully visible this far from the camera", Vector) = (1.5, 6, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _NearFade;
                float _Width;
                float _Spread;
                float _MinPixels;
                float _Now;
                float _Seconds;
            CBUFFER_END

            struct Attributes
            {
                float3 position : POSITION;
                float3 direction : TEXCOORD0;
                float3 sideBornOpacity : TEXCOORD1;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                // Across the stripe, opacity, and distance to the camera.
                float3 look : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float age = (_Now - input.sideBornOpacity.y) / _Seconds;
                if (age >= 1)
                {
                    // All corners in one place draw nothing.
                    output.position = float4(0, 0, 0, 1);
                    output.look = 0;
                    return output;
                }
                float depth = max(-TransformWorldToView(input.position).z, 0);
                float metersPerPixel = 2 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                float width = max(_Width * lerp(1, _Spread, age), _MinPixels * metersPerPixel);
                // The same for both ends of a piece, so the stripe never twists.
                float3 across = cross(input.direction, input.position - _WorldSpaceCameraPos);
                across /= max(length(across), 0.0001);
                float3 world = input.position + across * (input.sideBornOpacity.x * width * 0.5);
                output.position = TransformWorldToHClip(world);
                output.look = float3(input.sideBornOpacity.x, input.sideBornOpacity.z * (1 - age), depth);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half soft = 1 - input.look.x * input.look.x;
                half nearby = smoothstep(_NearFade.x, _NearFade.y, input.look.z);
                return half4(_BaseColor.rgb, _BaseColor.a * input.look.y * soft * nearby);
            }
            ENDHLSL
        }
    }
}
