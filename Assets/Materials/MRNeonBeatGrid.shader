Shader "Custom/MRNeonBeatGrid"
{
    Properties
    {
        _GridColor ("Grid Color", Color) = (0, 0.95, 1, 0.75)
        _FillColor ("Fill Color", Color) = (0, 0, 0, 0)
        _CellSize ("Cell Size (m)", Range(0.1, 1.0)) = 0.35
        _LineWidth ("Line Width (px)", Range(0.5, 5.0)) = 0.9
        _Pulse ("Audio Pulse", Range(0, 1)) = 0.0
        _WaveSpeed ("Wave Speed", Range(0, 5)) = 1.8
        _FadeRadius ("Fade Radius (m)", Range(1.0, 10.0)) = 3.2
        _OriginPos ("Wave Origin", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "UnlitNeonGrid"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _GridColor;
                half4 _FillColor;
                float _CellSize;
                float _LineWidth;
                float _Pulse;
                float _WaveSpeed;
                float _FadeRadius;
                float4 _OriginPos;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS  = posInputs.positionWS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float cell = 0.35;
                float3 pos = IN.positionWS / cell;
                float3 deriv = max(fwidth(pos), 0.0001);
                float3 d = abs(frac(pos - 0.5) - 0.5) / deriv;

                float halfW = (0.85 + _Pulse * 0.65) * 0.5;

                float lineXY = 1.0 - smoothstep(halfW, halfW + 1.0, min(d.x, d.y));
                float lineXZ = 1.0 - smoothstep(halfW, halfW + 1.0, min(d.x, d.z));
                float lineYZ = 1.0 - smoothstep(halfW, halfW + 1.0, min(d.y, d.z));

                float3 n = abs(normalize(IN.normalWS));
                float gridMask = (n.y >= n.x && n.y >= n.z)
                    ? lineXZ
                    : ((n.x >= n.z) ? lineYZ : lineXY);

                float dist = length(IN.positionWS - _OriginPos.xyz);
                float radialFade = 1.0 - smoothstep(1.6, 3.3, dist);
                float wave = 0.65 + 0.35 * sin(dist * 3.0 - _Time.y * _WaveSpeed);

                half3 rgb = _GridColor.rgb * lerp(0.85, 1.3, _Pulse);
                half alpha = gridMask * saturate((0.25 + _Pulse * 0.55) * wave) * radialFade;

                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}