Shader "Midnight Protocol/PS1 Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        _PsxAffineStrength ("Affine", Range(0,1)) = 0.35
        _PsxJitterMask ("Vertex Snapping", Range(0,1)) = 1
        _WorldTile ("World Texture Repeats Per Metre", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "PS1 Forward"
            Tags { "LightMode" = "UniversalForwardOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _PsxAffineStrength;
                half _PsxJitterMask;
                float _WorldTile;
                half _Cutoff;
            CBUFFER_END

            float _PsxJitterAmount;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 affineUV : TEXCOORD1;
                half3 lighting : TEXCOORD2;
                float fogDistance : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                half3 normal = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = position.positionCS;
                if (output.positionCS.w > 0.001)
                {
                    float2 grid = max(_ScaledScreenParams.xy * 0.5, 1.0);
                    float2 ndc = output.positionCS.xy / output.positionCS.w;
                    float2 snapped = round(ndc * grid) / grid;
                    output.positionCS.xy = lerp(ndc, snapped, saturate(_PsxJitterAmount) * _PsxJitterMask)
                        * output.positionCS.w;
                }

                float2 uv = input.uv;
                if (_WorldTile > 0)
                {
                    half3 face = abs(normal);
                    uv = (face.y > max(face.x, face.z) ? position.positionWS.xz :
                        (face.x > face.z ? position.positionWS.zy : position.positionWS.xy)) * _WorldTile;
                }
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                output.affineUV = float3(output.uv, 1.0) * output.positionCS.w;

                Light mainLight = GetMainLight();
                half3 extra = VertexLighting(position.positionWS, normal) * 0.35h;
                half3 direct = LightingLambert(mainLight.color, mainLight.direction, normal) * 0.55h + extra;
                output.lighting = min(1.35h, 0.49h + max(0.0h, SampleSH(normal)) * 0.35h + direct);
                output.fogDistance = max(0, -position.positionVS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uvAffine = input.affineUV.xy / max(0.001, input.affineUV.z);
                float2 uv = lerp(input.uv, uvAffine, _PsxAffineStrength);
                half4 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
                clip(surface.a - _Cutoff);

                half3 color = surface.rgb * input.lighting;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    float fogFactor = ComputeFogFactorZ0ToFar(max(0.0, input.fogDistance - 6.0));
                    float visibility = ComputeFogIntensity(fogFactor) * (1.0 - smoothstep(15.0, 18.0, input.fogDistance));
                    color = lerp(unity_FogColor.rgb, color, visibility);
                #endif
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
