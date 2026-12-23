Shader "Mesa Virtual/VisionShade"
{
    Properties
    {
        _Mask ("Mask", 2D) = "black" {}
        _Outside ("Outside", Range(0, 1)) = 1
        _Expand ("Expand", Vector) = (1, 1, 0, 0)
        _MaskScale ("Mask Scale", Vector) = (1, 1, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "VisionShade"
            Blend DstColor Zero
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Mask);
            SAMPLER(sampler_Mask);

            CBUFFER_START(UnityPerMaterial)
                float4 _Mask_ST;
                half _Outside;
                float4 _Expand;
                float4 _MaskScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 mapUv = (input.uv - 0.5) * _Expand.xy + 0.5;
                float inside = step(0.0, mapUv.x) * step(mapUv.x, 1.0) * step(0.0, mapUv.y) * step(mapUv.y, 1.0);
                half seen = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, mapUv * _MaskScale.xy).r * inside;
                half shade = lerp(_Outside, 1.0h, seen);
                return half4(shade, shade, shade, 1.0h);
            }
            ENDHLSL
        }
    }
}
