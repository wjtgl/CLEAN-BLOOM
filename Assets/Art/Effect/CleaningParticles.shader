Shader "CleanBloom/CleaningParticles"
{
    Properties
    {
        _MainTex ("Completion face", 2D) = "white" {}
        [PerRendererData] _Shape ("Particle shape", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Shape;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position.xyz);
                o.uv = uv;
                o.color = color;
                return o;
            }

            // CleaningParticles.Shape 순서. 모든 입자가 같은 머티리얼을 공유한다.
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                half4 c = i.color;
                if (_Shape < 0.5) // 물방울
                {
                    float glint = length(p - float2(-0.26, 0.32));
                    c.rgb = lerp(c.rgb, 1, 0.8 * (1 - smoothstep(0.08, 0.39, glint)));
                    c.a *= 1 - smoothstep(0.65, 0.98, r);
                }
                else if (_Shape < 1.5) // 안개
                {
                    float haze = saturate(1 - dot(p,p));
                    c.a *= haze * haze * haze;
                }
                else if (_Shape < 2.5) // 바닥의 물결
                {
                    float band = abs(r - 0.81);
                    c.a *= 0.68 * (1 - smoothstep(0.01, 0.055, band))
                         + 0.32 * (1 - smoothstep(0.02, 0.18, band));
                }
                else if (_Shape < 3.5) // 빛나는 네 갈래 별
                {
                    float2 a = abs(p);
                    float star = a.x + a.y + 7 * a.x * a.y;
                    c.rgb = lerp(c.rgb, 1, 1 - smoothstep(0.3, 0.84, star));
                    c.a *= 0.74 * (1 - smoothstep(0.76, 1.0, star))
                         + 0.26 * (1 - smoothstep(0.15, 0.96, r));
                }
                else if (_Shape < 4.5) // 완료 이모티콘과 흰 테두리
                {
                    half4 face = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p * 0.56 + 0.5);
                    c.rgb *= lerp(1, face.rgb, face.a * (1 - smoothstep(0.87, 0.90, r)));
                    c.a *= 1 - smoothstep(0.94, 0.99, r);
                }
                else // 가장자리가 둥글게 흩어지는 먼지 뭉치
                {
                    float puff = length(p - float2(-0.10, 0.22)) - 0.57;
                    puff = min(puff, length(p - float2(-0.43, -0.14)) - 0.39);
                    puff = min(puff, length(p - float2(0.36, -0.09)) - 0.47);
                    puff = min(puff, length(p - float2(0.02, -0.37)) - 0.36);
                    c.rgb *= 0.78 + 0.22 * smoothstep(-0.55, 0.25, p.y);
                    c.a *= 1 - smoothstep(-0.20, 0.13, puff);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
