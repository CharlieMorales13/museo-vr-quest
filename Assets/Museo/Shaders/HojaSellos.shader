// Hoja de timbres 100% procedural: dentado (perforacion), margen de papel, motivo por modo
// y un barrido de "lampara UV" que revela las bandas fosforescentes, como en los timbres reales.
Shader "Museo/HojaSellos"
{
    Properties
    {
        _Papel ("Papel", Color) = (0.96,0.94,0.88,1)
        _Fondo ("Fondo de la hoja", Color) = (0.12,0.1,0.09,1)
        _ColorA ("Color A", Color) = (0.6,0.2,0.15,1)
        _ColorB ("Color B", Color) = (0.1,0.35,0.5,1)
        _ColorC ("Color motivo", Color) = (1,0.82,0.4,1)
        _Columnas ("Columnas", Float) = 4
        _Filas ("Filas", Float) = 3
        [Enum(Greca,0,Sol,1,Hongo,2,Flor,3)] _Motivo ("Motivo", Float) = 0
        _UV ("Fluorescencia", Range(0,1)) = 1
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
                half4 _Papel; half4 _Fondo; half4 _ColorA; half4 _ColorB; half4 _ColorC;
                float _Columnas; float _Filas; float _Motivo; half _UV;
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

            float Motivo(float2 p, float modo)
            {
                float m = 0;
                if (modo < 0.5)          // greca escalonada + sol
                {
                    float k = fmod(floor(p.x * 8.0), 8.0);
                    float alto = (k < 4.0 ? k + 1.0 : 8.0 - k) / 4.0;
                    float yy = (p.y - 0.1) / 0.42;
                    m = (yy > 0.0 && yy < 1.0) ? step(yy, alto * 0.85) : 0.0;
                    m = max(m, step(length(p - float2(0.5, 0.76)), 0.13));
                }
                else if (modo < 1.5)     // sol con rayos
                {
                    float2 d = p - 0.5;
                    float r = length(d);
                    float a = atan2(d.y, d.x) / 6.2831 + 0.5;
                    float rayos = step(0.5, frac(a * 12.0)) * step(r, 0.42) * step(0.21, r);
                    m = max(rayos * 0.85, step(r, 0.17));
                }
                else if (modo < 2.5)     // hongo
                {
                    float2 e = (p - float2(0.5, 0.5)) / float2(0.34, 0.25);
                    float sombrero = step(dot(e, e), 1.0) * step(0.5, p.y);
                    float tallo = step(abs(p.x - 0.5), 0.075) * step(0.16, p.y) * step(p.y, 0.52);
                    m = max(sombrero, tallo);
                    float puntos = step(length(p - float2(0.4, 0.62)), 0.04) + step(length(p - float2(0.6, 0.6)), 0.035) + step(length(p - float2(0.5, 0.7)), 0.03);
                    m -= saturate(puntos) * sombrero * 2.0;
                }
                else                      // flor de cinco petalos
                {
                    float2 d = p - 0.5;
                    float r = length(d);
                    float a = atan2(d.y, d.x);
                    m = step(r, 0.2 + 0.13 * cos(5.0 * a));
                    m -= step(r, 0.07) * 2.0;
                }
                return m;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 g = i.uv * float2(_Columnas, _Filas);
                float2 id = floor(g);
                float2 q = frac(g);

                const float margen = 0.04;
                float2 s = (q - margen) / (1.0 - 2.0 * margen);
                if (s.x < 0.0 || s.y < 0.0 || s.x > 1.0 || s.y > 1.0) return _Fondo;

                // dentado: semicirculos recortados en las orillas
                const float r = 0.03;
                float hx = min(s.x, 1.0 - s.x);
                float hy = min(s.y, 1.0 - s.y);
                float cy = abs(frac(s.y * 10.0) - 0.5) / 10.0;
                float cx = abs(frac(s.x * 10.0) - 0.5) / 10.0;
                if (length(float2(hx, cy)) < r || length(float2(cx, hy)) < r) return _Fondo;

                half3 col = _Papel.rgb;
                const float borde = 0.1;
                float2 p = (s - borde) / (1.0 - 2.0 * borde);
                if (p.x > 0.0 && p.y > 0.0 && p.x < 1.0 && p.y < 1.0)
                {
                    float h = frac(sin(dot(id, float2(12.9898, 78.233))) * 43758.5453);
                    half3 base = lerp(_ColorA.rgb, _ColorB.rgb, h);
                    base *= 0.85 + 0.3 * p.y;
                    float m = Motivo(p, _Motivo);
                    col = lerp(base, _ColorC.rgb, saturate(m));
                    if (m < -0.5) col = _Papel.rgb;
                    float fr = min(min(p.x, 1.0 - p.x), min(p.y, 1.0 - p.y));
                    col = lerp(col, _Papel.rgb, step(0.02, fr) * step(fr, 0.035));
                }
                else if (s.y < borde && s.x > borde && s.x < 0.38)
                {
                    // valor facial: pequena barra de tinta en el margen inferior
                    col = lerp(col, _ColorA.rgb * 0.6, step(abs(s.y - borde * 0.5), 0.018));
                }

                // lampara UV que recorre la hoja y revela las bandas fosforescentes
                float t = frac(_Time.y * 0.08) * 1.6 - 0.3;
                float banda = 1.0 - smoothstep(0.0, 0.14, abs(i.uv.x - t));
                float barras = step(abs(s.x - 0.25), 0.03) + step(abs(s.x - 0.75), 0.03);
                col = lerp(col, col * 0.3 + half3(0.55, 1.0, 0.35) * barras * 0.9 + half3(0.15, 0.05, 0.3), banda * _UV);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
