Shader "EclipseGrass"
{
    Properties
    {
        _BottomColor ("Bottom Color", Color) = (0.1, 0.4, 0.1, 1)
        _TopColor ("Top Color", Color) = (0.3, 0.7, 0.2, 1)
        _WindSpeed ("Wind Speed", Float) = 1.0
        _WindStrength ("Wind Strength", Float) = 0.5
        _GrassHeight ("Grass Height", Float) = 0.5
        _Taper ("Taper", Range(0, 1)) = 0.8
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2g
            {
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct g2f
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BottomColor;
                float4 _TopColor;
                float _WindSpeed;
                float _WindStrength;
                float _GrassHeight;
                float _Taper;
            CBUFFER_END

            v2g vert(Attributes input)
            {
                v2g output = (v2g)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            g2f CreateVertex(float3 positionWS, float4 color, v2g templateVert)
            {
                g2f output = (g2f)0;
                UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(templateVert, output);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = color;
                return output;
            }

            [maxvertexcount(12)]
            void geom(triangle v2g input[3], inout TriangleStream<g2f> outStream)
            {
                UNITY_SETUP_INSTANCE_ID(input[0]);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input[0]);

                for (int b = 0; b < 3; b++)
                {
                    outStream.Append(CreateVertex(input[b].positionWS, _BottomColor, input[b]));
                }
                outStream.RestartStrip();

                float bladeHalfWidth = 0.04 * (1.0 - _Taper * 0.6);

                for (int i = 0; i < 3; i++)
                {
                    float3 p = input[i].positionWS;
                    float3 up = normalize(input[i].normalWS);
                    float3 side = normalize(cross(up, float3(0.0, 0.0, 1.0)) + float3(0.001, 0.0, 0.0));

                    float wave = sin(_Time.y * _WindSpeed + (p.x + p.z) * 1.5);
                    float3 windOffset = float3(
                        wave * _WindStrength * 0.25,
                        0.0,
                        cos(_Time.y * _WindSpeed * 0.8 + p.z) * _WindStrength * 0.15
                    );

                    float3 baseLeft = p - side * bladeHalfWidth;
                    float3 baseRight = p + side * bladeHalfWidth;
                    float3 tip = p + up * _GrassHeight + windOffset;

                    outStream.Append(CreateVertex(baseLeft, _BottomColor, input[i]));
                    outStream.Append(CreateVertex(baseRight, _BottomColor, input[i]));
                    outStream.Append(CreateVertex(tip, _TopColor, input[i]));
                    outStream.RestartStrip();
                }
            }

            half4 frag(g2f input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(input.color);
            }
            ENDHLSL
        }
    }
}
