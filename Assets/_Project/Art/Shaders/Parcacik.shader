// Dosya: Assets/_Project/Art/Shaders/Parcacik.shader
// Objeye eklenmez; partikül ve kılıç izi malzemeleri bu shader'ı kullanır (M_Parcacik_*, M_KilicIzi).
// URP uyumlu, ışıksız, sisi destekleyen basit partikül shader'ı.
// "Toplamalı" = 1: ışık gibi parlar (ateş, kıvılcım, iz). 0: normal saydam (kan, toz).
// Tek blend durumu (önceden çarpılmış alfa) iki modu da karşılar, ek anahtar kelime gerekmez.
// Yumuşak parçacık: kamera derinlik dokusuyla, parçacık duvar/zemin ile kesiştiği yerde sert kenar yerine
// "Yumusak" metre boyunca söner (kameralarda Depth Texture açık; yoksa doku boş gelir ve etki kapanır).
Shader "GameCore/Parcacik"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        [HDR] _BaseColor ("Renk (HDR)", Color) = (1, 1, 1, 1)
        [ToggleUI] _Additive ("Toplamali (isik gibi)", Float) = 1
        _Yumusak ("Yumusak kesisim (m)", Float) = 0.4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Additive;
                float _Yumusak;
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
                float4 ekranPos : TEXCOORD2;
                float derinlik : TEXCOORD3;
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
                output.ekranPos = positions.positionNDC;
                output.derinlik = -positions.positionVS.z;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor * input.color;
                half alpha = saturate(c.a);
                if (_Yumusak > 0.001)
                {
                    float ham = SampleSceneDepth(input.ekranPos.xy / input.ekranPos.w);
                    float sahne = (unity_OrthoParams.w == 0.0) ? LinearEyeDepth(ham, _ZBufferParams) : LinearDepthToEyeDepth(ham);
                    alpha *= (half)saturate((sahne - input.derinlik) / _Yumusak);
                }
                half3 rgb = c.rgb * alpha;
                half outAlpha = alpha * (1.0h - _Additive);
                // Sis: toplamalı parçacık siyaha, saydam parçacık sis rengine doğru söner.
                rgb = MixFogColor(rgb, unity_FogColor.rgb * outAlpha, input.fogFactor);
                return half4(rgb, outAlpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
