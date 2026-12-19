Shader "CleanBloom/FirstPerson"
{
    Properties
    {
        [MainTexture] _BaseMap ("Glove", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Finish", Range(0,1)) = .45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+30" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 eye : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 p = TransformWorldToView(TransformObjectToWorld(position));
                // 화면상의 크기는 유지하고 벽 근처에서도 손과 손잡이를 보이게 한다.
                float z = max(.001, -p.z);
                float depth = .061 + .21*z;
                o.clip = mul(UNITY_MATRIX_P, float4(p * (depth/z), 1));
                o.normal = TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                o.eye = -p;
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 n = normalize(i.normal);
                half3 view = normalize(i.eye);
                half3 key = normalize(half3(-.42,.78,.46));
                half3 bounce = lerp(half3(.59,.46,.44), half3(.79,.88,.98), n.y*.5+.5);
                half diffuse = saturate(dot(key,n)*.72+.28);
                half edge = pow(1-saturate(dot(view,n)), 3.6);
                half highlight = pow(saturate(dot(n,normalize(key+view))), 34);
                half3 color = base * (bounce*.86 + half3(.55,.51,.41)*diffuse);
                color += edge * half3(.065,.082,.084) + highlight * _Smoothness*.32;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
