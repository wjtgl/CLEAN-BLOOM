Shader "CleanBloom/SummerSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Sky { float4 pos : SV_POSITION; float3 direction : TEXCOORD0; };
            Sky Vert(float4 p : POSITION)
            {
                Sky o;
                o.pos = TransformObjectToHClip(p.xyz);
                o.direction = p.xyz;
                return o;
            }
            half4 Frag(Sky i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float up = saturate(d.y);
                half3 sky = lerp(half3(.48,.89,1),half3(.062,.51,1),pow(up,.54));
                sky += .21 * pow(saturate(dot(d,normalize(float3(.38,.8,-.42)))),8);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
