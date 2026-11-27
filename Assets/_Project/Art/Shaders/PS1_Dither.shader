Shader "Hidden/Midnight Protocol/PS1 Dither"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            uint Bayer2(uint2 pixel)
            {
                return ((pixel.x ^ pixel.y) << 1) | pixel.y;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = LinearToSRGB(color);
                #endif

                uint2 pixel = uint2(input.positionCS.xy);
                uint bayer = 4u * Bayer2(pixel & 1u) + Bayer2((pixel >> 1u) & 1u);
                half threshold = (bayer + 0.5h) / 16.0h;
                color = floor(saturate(color) * 31.0h + threshold) / 31.0h;

                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = SRGBToLinear(color);
                #endif
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}
