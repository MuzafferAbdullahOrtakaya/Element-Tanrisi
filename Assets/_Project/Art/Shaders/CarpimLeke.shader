// Dosya: Assets/_Project/Art/Shaders/CarpimLeke.shader
// Objeye eklenmez; M_Leke_* malzemeleri bu shader'ı kullanır (yerdeki toz/ıslaklık/tekerlek izi, duvardaki is).
// "Çarpımlı leke": arkasındaki görüntüyü (ışığı ve gölgesiyle birlikte) yalnızca koyulaştırır/renklendirir.
// Böylece leke gölgede de güneşte de doğru görünür; ek ışık hesabı yoktur, çok ucuzdur (RTX 2050 için uygun).
// Doku: RGB = lekenin rengi (çarpılır), A = yoğunluk. _BaseColor.rgb rengi tonlar, _BaseColor.a gücü belirler.
Shader "GameCore/CarpimLeke"
{
    Properties
    {
        _BaseMap ("Leke dokusu (A = yogunluk)", 2D) = "white" {}
        _BaseColor ("Ton (A = guc)", Color) = (0.7, 0.62, 0.52, 0.6)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-100"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend DstColor Zero
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            Name "Leke"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float fogFactor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half a = saturate(t.a * _BaseColor.a * input.color.a);
                half3 carpan = lerp(half3(1.0h, 1.0h, 1.0h), t.rgb * _BaseColor.rgb * input.color.rgb, a);
                // Sis: uzakta leke etkisini kaybeder (sis rengi koyulaşmasın).
                carpan = MixFogColor(carpan, half3(1.0h, 1.0h, 1.0h), input.fogFactor);
                return half4(carpan, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
