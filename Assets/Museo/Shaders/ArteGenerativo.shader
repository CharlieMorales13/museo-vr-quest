// Cuadros animados 100% procedurales (sin texturas): plasma, roseton tipo talavera y ondas.
Shader "Museo/ArteGenerativo"
{
    Properties
    {
        _ColorA ("Color A", Color) = (0.05,0.1,0.35,1)
        _ColorB ("Color B", Color) = (0.95,0.45,0.2,1)
        _ColorC ("Color C", Color) = (1,0.85,0.4,1)
        [Enum(Plasma,0,Roseton,1,Ondas,2)] _Modo ("Modo", Float) = 0
        _Velocidad ("Velocidad", Range(0,3)) = 0.6
        _Fase ("Fase", Range(0,6.3)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA; half4 _ColorB; half4 _ColorC; half _Modo; half _Velocidad; half _Fase;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half3 Paleta(half s)
            {
                s = frac(s);
                half3 c = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.0, 0.5, s));
                return lerp(c, _ColorC.rgb, smoothstep(0.5, 1.0, s));
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y * _Velocidad + _Fase * 7.0;
                float2 p = (i.uv - 0.5) * float2(1.45, 1.0);
                float cs = cos(_Fase), sn = sin(_Fase);
                p = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs) * (1.0 + _Fase * 0.15);
                half3 col;
                if (_Modo < 0.5)
                {
                    float v = sin(p.x * 9.0 + t) + sin(p.y * 11.0 + t * 1.3)
                            + sin((p.x + p.y) * 8.0 + t * 0.7) + sin(length(p) * 18.0 - t * 2.0);
                    col = Paleta(v * 0.125 + 0.5 + t * 0.05);
                }
                else if (_Modo < 1.5)
                {
                    float r = length(p);
                    float a = atan2(p.y, p.x);
                    float pet = abs(cos(a * 4.0 + t * 0.4));
                    float anillos = sin(r * 34.0 - t * 1.5);
                    float forma = smoothstep(0.02, 0.0, abs(r - 0.32 * pet - 0.05)) + smoothstep(0.015, 0.0, abs(r - 0.42));
                    float estrella = smoothstep(0.03, 0.0, abs(frac(a * 1.2732 + r * 2.0 - t * 0.1) - 0.5) * r);
                    col = Paleta(pet * 0.6 + anillos * 0.1 + 0.15) * (0.55 + 0.45 * pet);
                    col = lerp(col, _ColorC.rgb, saturate(forma + estrella * 0.6));
                    col *= smoothstep(0.75, 0.35, r) * 0.6 + 0.4;
                }
                else
                {
                    float2 c1 = float2(sin(t * 0.7), cos(t * 0.5)) * 0.25;
                    float2 c2 = float2(cos(t * 0.6), sin(t * 0.8)) * 0.25;
                    float w = sin(length(p - c1) * 40.0 - t * 3.0) + sin(length(p - c2) * 40.0 - t * 3.0);
                    col = Paleta(w * 0.25 + 0.5);
                    col += _ColorC.rgb * smoothstep(1.6, 2.0, w) * 0.5;
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
