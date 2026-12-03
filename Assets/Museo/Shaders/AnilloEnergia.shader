// Anillo de energia animado (aditivo) sobre cada pedestal.
Shader "Museo/AnilloEnergia"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.3,0.8,1,1)
        _Intensidad ("Intensidad", Range(0,6)) = 1
        _Segmentos ("Segmentos", Range(2,40)) = 16
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half _Intensidad; half _Segmentos;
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

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float a = atan2(p.y, p.x) / 6.2831 + 0.5;
                float t = _Time.y;
                float exterior = smoothstep(0.06, 0.0, abs(r - 0.86));
                float seg = step(0.45, frac(a * _Segmentos + t * 0.25));
                float interior = smoothstep(0.035, 0.0, abs(r - 0.7)) * seg;
                float pulso = smoothstep(0.08, 0.0, abs(r - frac(t * 0.5) * 0.9)) * (1.0 - r);
                float halo = smoothstep(0.95, 0.2, r) * 0.12;
                float m = (exterior + interior * 0.8 + pulso * 0.7 + halo) * step(r, 1.0);
                return half4(_Color.rgb * m * _Intensidad, 1);
            }
            ENDHLSL
        }
    }
}
