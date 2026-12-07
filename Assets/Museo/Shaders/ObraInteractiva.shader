// Shader de las obras interactivas: luz principal + probes, brillo especular,
// borde fresnel, lineas holograficas opcionales y resplandor controlado por script.
Shader "Museo/ObraInteractiva"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1,1,1,1)
        [MainTexture] _MainTex ("Textura", 2D) = "white" {}
        _Cutoff ("Recorte alpha", Range(0,1)) = 0.5
        _RimColor ("Color de borde", Color) = (0.4,0.8,1,1)
        _RimPower ("Potencia de borde", Range(0.5,8)) = 3
        _Specular ("Brillo especular", Range(0,2)) = 0.6
        _Gloss ("Dureza", Range(4,256)) = 64
        _Scan ("Lineas holograficas", Range(0,1)) = 0
        _Iridiscencia ("Iridiscencia", Range(0,1)) = 0
        _Glow ("Resplandor (script)", Range(0,3)) = 0
        _Flash ("Destello (script)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _BaseColor; half4 _RimColor; half _Cutoff;
                half _RimPower; half _Specular; half _Gloss; half _Scan; half _Iridiscencia; half _Glow; half _Flash;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half3 sh : TEXCOORD2;
                float2 uv : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.sh = SampleSH(o.normalWS);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);
                half3 albedo = _BaseColor.rgb * tex.rgb;
                float3 n = normalize(i.normalWS);
                float3 vdir = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light luz = GetMainLight();
                half ndl = saturate(dot(n, luz.direction)) * 0.8 + 0.2;
                half3 difusa = albedo * (luz.color * ndl + i.sh * 1.4);
                float3 h = normalize(luz.direction + vdir);
                half spec = pow(saturate(dot(n, h)), _Gloss) * _Specular;
                half nv = saturate(dot(n, vdir));
                half borde = pow(1.0 - nv, _RimPower);
                // iridiscencia: paleta coseno segun el angulo de vista
                half3 iri = 0.5 + 0.5 * cos(6.2831 * (half3(0.0, 0.33, 0.67) + nv * 1.5 + _Time.y * 0.1));
                half3 colBorde = lerp(_RimColor.rgb, iri, _Iridiscencia);
                half scan = _Scan * (0.5 + 0.5 * sin(i.positionWS.y * 140.0 - _Time.y * 6.0));
                half3 col = difusa + spec * (luz.color + 0.3)
                          + colBorde * borde * (0.8 + _Glow)
                          + colBorde * scan * 0.35
                          + albedo * _Glow * 0.35
                          + _Flash.xxx * 0.8;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
