Shader "CyberArena/MobileLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.75, 0.80, 0.88, 1)
        _RimColor ("Rim Color", Color) = (0.15, 0.70, 0.95, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.5
        _AmbientStrength ("Ambient Strength", Range(0.05, 0.6)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 150

        Pass
        {
            Name "MobileForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half3 normalWS     : TEXCOORD1;
                half3 viewDirWS    : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                half _AmbientStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.viewDirWS = half3(GetWorldSpaceNormalizeViewDir(posInputs.positionWS));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 n = normalize(input.normalWS);
                half3 v = normalize(input.viewDirWS);

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(n, half3(mainLight.direction)));
                half3 lighting = half3(mainLight.color) * ndotl + _AmbientStrength;

                half rim = pow(saturate(1.0h - saturate(dot(n, v))), _RimPower);
                half3 finalRgb = albedo.rgb * lighting + _RimColor.rgb * (rim * 0.35h);
                return half4(finalRgb, albedo.a);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Simple Lit"
}
