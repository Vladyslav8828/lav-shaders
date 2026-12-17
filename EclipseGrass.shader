Shader "EclipseGrass"
{
    Properties
    {
        _BottomColor ("Bottom Color", Color) = (0.1, 0.4, 0.1, 1)
        _TopColor ("Top Color", Color) = (0.35, 0.75, 0.2, 1)
        _WindSpeed ("Wind Speed", Float) = 1.2
        _WindStrength ("Wind Strength", Float) = 0.5
        _GrassHeight ("Grass Height", Float) = 0.18
        _BladeWidth ("Blade Width", Float) = 0.025
        _Taper ("Taper", Range(0, 1)) = 0.8
        _BladesPerFace ("Blades Per Sub-Triangle", Range(1, 11)) = 10
        _TessellationFactor ("Tessellation Density", Range(1, 8)) = 4
        [MainTexture] _BaseMap ("Ground Texture 2D", 2D) = "white" {}
        _BaseMap_Atlas ("Ground Texture Array", 2DArray) = "" {}
        _UseAtlas ("Use Texture Array Atlas", Float) = 0
        _BaseMap_AtlasSlice ("Atlas Slice", Float) = 0
        _BaseMap_AtlasSliceSource ("Atlas Slice Source", Float) = 0
        [MainColor] _BaseColor ("Ground Tint", Color) = (1, 1, 1, 1)
        _RootDarkness ("Root Shadow", Range(0.1, 1.0)) = 0.55
        _TipBrightness ("Tip Highlight", Range(0.8, 1.8)) = 1.15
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
            #pragma target 4.6
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma geometry geom
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D_ARRAY(_BaseMap_Atlas);
            SAMPLER(sampler_BaseMap_Atlas);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ControlPoint
            {
                float3 positionWS : INTERNALTESSPOS;
                float3 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct TessFactors
            {
                float edge[3] : SV_TessFactor;
                float inside : SV_InsideTessFactor;
            };

            struct d2g
            {
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct g2f
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float3 uv : TEXCOORD0;
                float bladeT : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BottomColor;
                float4 _TopColor;
                float _WindSpeed;
                float _WindStrength;
                float _GrassHeight;
                float _BladeWidth;
                float _Taper;
                float _BladesPerFace;
                float _TessellationFactor;
                float4 _BaseMap_ST;
                float _UseAtlas;
                float _BaseMap_AtlasSlice;
                float _BaseMap_AtlasSliceSource;
                float4 _BaseColor;
                float _RootDarkness;
                float _TipBrightness;
            CBUFFER_END

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            ControlPoint vert(Attributes input)
            {
                ControlPoint output = (ControlPoint)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.uv = float3(TRANSFORM_TEX(input.uv.xy, _BaseMap), input.uv.z);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }

            TessFactors PatchConstantFunc(InputPatch<ControlPoint, 3> patch)
            {
                TessFactors f;
                float3 faceNormal = normalize(patch[0].normalWS + patch[1].normalWS + patch[2].normalWS);
                float camDist = distance(patch[0].positionWS, _WorldSpaceCameraPos);
                float tess = (faceNormal.y < 0.75 || camDist > 22.0) ? 1.0 : max(1.0, _TessellationFactor);

                f.edge[0] = tess;
                f.edge[1] = tess;
                f.edge[2] = tess;
                f.inside = tess;
                return f;
            }

            [domain("tri")]
            [outputcontrolpoints(3)]
            [outputtopology("triangle_cw")]
            [partitioning("integer")]
            [patchconstantfunc("PatchConstantFunc")]
            ControlPoint hull(InputPatch<ControlPoint, 3> patch, uint id : SV_OutputControlPointID)
            {
                return patch[id];
            }

            [domain("tri")]
            d2g domain(TessFactors factors, OutputPatch<ControlPoint, 3> patch, float3 bary : SV_DomainLocation)
            {
                d2g output = (d2g)0;
                UNITY_TRANSFER_INSTANCE_ID(patch[0], output);
                UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(patch[0], output);

                output.positionWS =
                    patch[0].positionWS * bary.x +
                    patch[1].positionWS * bary.y +
                    patch[2].positionWS * bary.z;

                output.normalWS = normalize(
                    patch[0].normalWS * bary.x +
                    patch[1].normalWS * bary.y +
                    patch[2].normalWS * bary.z
                );

                output.uv = patch[0].uv * bary.x + patch[1].uv * bary.y + patch[2].uv * bary.z;
                output.color = patch[0].color * bary.x + patch[1].color * bary.y + patch[2].color * bary.z;
                return output;
            }

            g2f CreateVertex(float3 positionWS, float4 color, float3 uv, d2g templateVert, float bladeT)
            {
                g2f output = (g2f)0;
                UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(templateVert, output);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.color = color;
                output.uv = uv;
                output.bladeT = bladeT;
                return output;
            }

            g2f CreateVertex(float3 positionWS, float3 uv, d2g templateVert, float bladeT)
            {
                return CreateVertex(positionWS, templateVert.color, uv, templateVert, bladeT);
            }

            [maxvertexcount(36)]
            void geom(triangle d2g input[3], inout TriangleStream<g2f> outStream)
            {
                d2g v0 = input[0];
                d2g v1 = input[1];
                d2g v2 = input[2];

                UNITY_SETUP_INSTANCE_ID(v0);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v0);

                float3 a = v0.positionWS;
                float3 b = v1.positionWS;
                float3 c = v2.positionWS;

                outStream.Append(CreateVertex(a, v0.uv, v0, 0.0));
                outStream.Append(CreateVertex(b, v1.uv, v1, 0.0));
                outStream.Append(CreateVertex(c, v2.uv, v2, 0.0));
                outStream.RestartStrip();

                float3 faceNormal = normalize(v0.normalWS + v1.normalWS + v2.normalWS);
                if (faceNormal.y < 0.75) return;
                if (v0.color.a + v1.color.a + v2.color.a < 1.5) return;

                int triSlice = (_BaseMap_AtlasSliceSource > 0.5) ? (int)round(v0.uv.z) : (int)round(_BaseMap_AtlasSlice);
                if (_UseAtlas > 0.5 && triSlice != 14 && triSlice != 17 && triSlice != 52) return;

                float3 tangent = normalize(cross(faceNormal, float3(0.0, 0.0, 1.0)) + float3(0.001, 0.0, 0.0));
                float3 bitangent = cross(faceNormal, tangent);

                int bladeCount = clamp((int)_BladesPerFace, 1, 11);
                float halfW = _BladeWidth * (1.0 - _Taper * 0.5);

                for (int i = 0; i < bladeCount; i++)
                {
                    float2 seed = a.xz * 13.7 + b.xz * 7.3 + float2(i * 19.19, i * 47.73);
                    float r1 = Hash12(seed);
                    float r2 = Hash12(seed + 11.37);
                    float sqrtR1 = sqrt(r1);

                    float w_a = 1.0 - sqrtR1;
                    float w_b = sqrtR1 * (1.0 - r2);
                    float w_c = sqrtR1 * r2;

                    float3 p = w_a * a + w_b * b + w_c * c;

                    float3 blade_uv = v0.uv * w_a + v1.uv * w_b + v2.uv * w_c;

                    float angle = Hash12(seed + 29.1) * 6.2831853;
                    float heightScale = (0.7 + Hash12(seed + 53.7) * 0.6);
                    float3 side = tangent * cos(angle) + bitangent * sin(angle);

                    float wave = sin(_Time.y * _WindSpeed + (p.x + p.z) * 1.8);
                    float3 windOffset = float3(
                        wave * _WindStrength * 0.25 * heightScale,
                        0.0,
                        cos(_Time.y * _WindSpeed * 0.85 + p.z * 1.4) * _WindStrength * 0.15 * heightScale
                    );

                    float3 baseLeft = p - side * halfW;
                    float3 baseRight = p + side * halfW;
                    float3 tip = p + faceNormal * (_GrassHeight * heightScale) + windOffset;

                    outStream.Append(CreateVertex(baseLeft, _BottomColor, blade_uv, v0, 0.0));
                    outStream.Append(CreateVertex(baseRight, _BottomColor, blade_uv, v0, 0.0));
                    outStream.Append(CreateVertex(tip, _TopColor, blade_uv, v0, 1.0));
                    outStream.RestartStrip();
                }
            }

            half4 frag(g2f input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 surfaceCol;
                if (_UseAtlas > 0.5)
                {
                    float slice = (_BaseMap_AtlasSliceSource > 0.5) ? round(input.uv.z) : round(_BaseMap_AtlasSlice);
                    surfaceCol = SAMPLE_TEXTURE2D_ARRAY_LOD(_BaseMap_Atlas, sampler_BaseMap_Atlas, input.uv.xy, slice, 0).rgb;
                }
                else
                {
                    surfaceCol = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, input.uv.xy, 0).rgb;
                }

                surfaceCol *= _BaseColor.rgb;

                half3 finalColor;
                float shade = lerp(_RootDarkness, _TipBrightness, pow(saturate(input.bladeT), 0.75));
                finalColor = saturate(surfaceCol * shade);
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
