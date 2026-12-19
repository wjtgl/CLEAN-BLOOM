Shader "CleanBloom/Daylight"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _SurfaceKind ("Surface", Float) = 0
        _TileA ("Light tile", Color) = (1,1,1,1)
        _TileB ("Dark tile", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _TileA, _TileB;
                float _SurfaceKind;
            CBUFFER_END
            struct Output
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
            };
            Output Vert(float4 p : POSITION, float3 n : NORMAL, half4 c : COLOR)
            {
                Output o;
                o.world = TransformObjectToWorld(p.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                o.color = half4(SRGBToLinear(c.rgb), c.a);
                return o;
            }

            float Hash(float2 p)
            {
                float3 p3 = frac(p.xyx * float3(.1031, .1030, .0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // 0 = 가구와 건물, 1 = 타일, 2 = 선착장 원목, 3 = 바다
            half3 Flooring(float2 p)
            {
                bool deck = _SurfaceKind > 1.5;
                float2 uv = (p + float2(6,3.5)) * (deck ? float2(2.5,1.0/7.0) : float2(16.0/12.0,9.0/7.0));
                float2 cell = floor(uv);
                float2 edge = .5 - abs(frac(uv) - .5);
                float joint = deck ? edge.x : min(edge.x,edge.y);
                float aa = max(.001, fwidth(joint));
                float grout = 1 - smoothstep(.0, (deck ? .021 : .009)+aa, joint);
                float pick = deck ? Hash(cell) : frac(dot(cell,float2(.5,.5)))*2;
                half3 col = lerp(_TileA.rgb,_TileB.rgb,pick);
                if (deck)
                {
                    float phase = p.x * 150 + 4*sin(p.y*2+p.x*13) + sin(p.y*5+p.x*61);
                    col *= 1 + .021*sin(phase) + .023*sin(phase*.44);
                }
                else
                {
                    col *= .986 + .028*Hash(cell);
                    float window = smoothstep(2,5.5,abs(p.x)) * (1-smoothstep(1.25,2,abs(p.y)));
                    col += half3(.09,.075,.055) * window;
                }
                return col * (1 - (deck ? .30 : .14)*grout);
            }

            half3 Sea(float3 p)
            {
                float t = _Time.y;
                float2 uv = p.xz;
                float distanceFade = smoothstep(4,58,length(uv));
                half3 c = lerp(half3(.057,.77,.79),half3(.018,.47,.88),distanceFade);
                float phase = uv.x * 4.1 + sin(uv.y*1.7 + t) + sin(uv.y*3 - t*.54) + t*1.3;
                float gleam = sin(phase) + .45*sin(phase*2.7 + uv.y*2.1 - t*1.6);
                float variation = sin(uv.x * 2 + uv.y*4.2 - t) * sin(uv.y*.8 + t*.6);
                float clarity = 1-smoothstep(.5,2.8,fwidth(phase));
                c += .025*gleam*clarity;
                c += smoothstep(1.62,1.98,gleam + variation) * clarity;
                return lerp(c,half3(.34,.84,1),smoothstep(58,190,length(uv)));
            }

            half4 Frag(Output i) : SV_Target
            {
                if (_SurfaceKind > 2.5) return half4(Sea(i.world),1);
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 base = _SurfaceKind < 0.5 ? i.color.rgb : Flooring(i.world.xz);
                half shadow = sun.shadowAttenuation;
                float ndl = dot(n,sun.direction);
                half3 bounce = lerp(half3(.67,.60,.57),half3(.79,.86,.99),n.y*.5+.5);
                float diffuse = saturate(.68*ndl+.32);
                half3 light = bounce*.99 + half3(1,.94,.82)*(.55*diffuse)*(0.18+.82*shadow);
                if (_SurfaceKind > .5)
                    light = bounce*.72 + half3(1,.94,.85)*(.46*diffuse)*(.17+.83*shadow);
                // 접촉면과 모서리는 부드럽게 어둡게, 하늘 쪽 모서리에는 가느다란 반사광.
                float ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip),false).indirectAmbientOcclusion;
                float edge = pow(1-saturate(dot(n,v)),3);
                float gloss = pow(saturate(dot(n,normalize(sun.direction+v))),32);
                half3 col = base * light + (.058*edge + .068*gloss*shadow)*half3(1,.94,.8);
                col *= (.17 + .83*ao);
                if (_SurfaceKind < .5)
                {
                    col *= lerp(.72,1,smoothstep(-.04,.46,i.world.y));
                    col += base*.055 * saturate((i.world.y-.5)*.45);
                    col = lerp(i.color.rgb * 1.27,col,i.color.a);
                }
                float fade = smoothstep(10,75,length(i.world - _WorldSpaceCameraPos))*.44;
                col = lerp(col,half3(.62,.88,1),fade);
                return half4(col * _BaseColor.rgb,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
