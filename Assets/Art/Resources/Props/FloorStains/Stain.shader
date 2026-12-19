Shader "CleanBloom/Floor Stain"
{
    Properties
    {
        [NoScaleOffset] _StainMap ("Stain artwork", 2D) = "white" {}
        [HideInInspector] _StainSize ("Artwork width (metres)", Float) = 0
        [Enum(CleanBloom.DepositType)] _Pattern ("Deposit", Float) = 0
        _Relief ("Height (metres)", Range(0,0.08)) = 0.047
        _Grit ("Grain", Range(0,1)) = 0.9
        _Wetness ("Wetness", Range(0,1)) = 0.05
        _Dark ("Shadow", Color) = (0.25,0.095,0.04,1)
        _Light ("Clay", Color) = (0.76,0.46,0.24,1)
        [HideInInspector] _Progress ("Progress", Float) = 0
        [HideInInspector] _Focus ("Focused", Float) = 0
        [HideInInspector] _LastSpot ("Floor sweep", Float) = 0
        [HideInInspector] _Finish ("Finish", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_StainMap);
            SAMPLER(sampler_StainMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Light, _Dark;
                float _StainSize;
                float _Pattern, _Relief, _Grit, _Wetness;
                float _Progress, _Focus, _Finish, _LastSpot;
            CBUFFER_END

            // All features live in the one-metre local XZ patch. An offset tied to
            // the stain's origin varies clumps without noise swimming as we move.
            float2 Hash22(float2 p)
            {
                float3 k = frac(p.xyx * float3(.1031,.1030,.0973));
                k += dot(k, k.yzx + 33.33);
                return frac((k.xx + k.yz) * k.zy);
            }

            float2 Noise(float2 p)
            {
                float2 i = floor(p), w = frac(p);
                w = w*w*(3-2*w);
                return lerp(lerp(Hash22(i),Hash22(i+float2(1,0)),w.x),
                            lerp(Hash22(i+float2(0,1)),Hash22(i+1),w.x),w.y);
            }

            // Distance to a clod, separation from its neighbour, random size.
            float3 Clods(float2 p)
            {
                float2 base = floor(p), f = frac(p);
                float closest = 8, next = 8, id = 0;
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 o = float2(x,y);
                    float2 rnd = Hash22(base+o);
                    float2 v = o + .11 + .78*rnd - f;
                    float d = dot(v,v);
                    next = min(next,max(closest,d));
                    if (d < closest) { closest = d; id = frac(rnd.x*17.7 + rnd.y*11.2); }
                }
                return float3(sqrt(closest),sqrt(next)-sqrt(closest),id);
            }

            float Pad(float2 p, float2 radius)
            {
                return (1-length(p/radius))*min(radius.x,radius.y);
            }

            // Large central pad with two heels, four smaller angled toe prints.
            float Paw(float2 p, float turn)
            {
                p += turn*float2(p.y,-p.x);
                p.x = abs(p.x);
                float2 heel = p - float2(.057,-.083);
                float core = Pad(p+float2(0,.052),float2(.104,.079));
                float side = Pad(heel+float2(.48*heel.y,0),float2(.060,.055));
                float pad = max(core,side) + .011*pow(saturate(1-abs(core-side)/.044),2);
                float2 toe = p-float2(.039,.091);
                toe.x += .14*toe.y;
                float2 outer = p-float2(.116,.046);
                outer.x += .42*outer.y;
                return max(pad,max(Pad(toe,float2(.031,.047)),Pad(outer,float2(.030,.041))));
            }

            struct Deposit
            {
                float elevation;    // normalized, before the stroke
                float density;      // opaque tuft or fine powder
                float value;        // clay palette
                float shadow;       // soft contact beyond silhouette
                float edge;
                float powder;
                float erosion;
            };

            float2 StainUV(float2 p) { return .5 + p / max(_StainSize, .001); }

            Deposit Shape(float2 p, float2 seed)
            {
                bool prints = _Pattern==4 || _Pattern==7;
                bool foam = _Pattern==5;
                bool cracked = _Pattern==0 || _Pattern==2;
                float2 drift = Noise(p*7.5+seed)-.5;
                float2 q = p + drift*(prints ? .010 : .053);
                float2 swirls = Noise(q*12-seed);
                float2 dust = Noise(q*46+seed);
                float d;
                if (_StainSize > 0)
                {
                    // A softened alpha edge gives the grid a rounded rim. Keep the
                    // full-resolution silhouette and the small spatters for Frag.
                    float coverage = SAMPLE_TEXTURE2D_LOD(_StainMap, sampler_StainMap, StainUV(p), 5).a;
                    d = (coverage - .5) * .08;
                }
                else if(prints)
                {
                    d = max(Paw(q-float2(.126,.126),.11),Paw(q+float2(.126,.126),-.13));
                    d += .003*(dust.x-.5);
                }
                else
                {
                    float2 v = float2(q.x+.14*q.y,q.y);
                    d = .283-length(v*float2(.94,1.1))
                        + .117*(swirls.x-.5) + .037*(dust.x-.5);
                    if(_Pattern==6) d += .016*sin(41*q.y+8*q.x);
                }

                // Rounded lobes at the perimeter break into crumbs and dust.
                float2 cellUV = foam ? p*14 : (q+.012*(dust-.5))*11;
                float3 cell = Clods(cellUV+seed);
                float size = lerp(.03, .33, cell.z*cell.z);
                float crumb = (size-cell.x)*(foam ? .0625 : .091);
                float band = smoothstep(-.017,.009,min(.409-length(p),d+(prints ? .049 : .104)));
                crumb -= .04*(1-band) + (prints ? .007 : 0);
                if (_StainSize > 0) crumb = -.1;
                float shape = max(d,crumb);
                float rim = smoothstep(-.004,.012,shape);
                float lump = saturate(1-cell.x*cell.x/max(size*size,.001));
                float mound = smoothstep(0,prints || _StainSize > 0 ? .036 : .175,d);
                float h = .11 + .51*mound + .24*swirls.y + .105*(dust.y-.5);
                float tone = .26+.25*swirls.y+.22*dust.x+.12*cell.z;
                if(cracked)
                {
                    float groove = 1-smoothstep(.008,.101,cell.y);
                    float plate = smoothstep(0,.24,cell.y);
                    h = h*(.79+.21*plate) - .07*groove;
                    tone += .14*plate-.35*groove;
                }
                else if(prints)
                {
                    float lip = 1-smoothstep(0,.023,abs(d-.018));
                    h = .34 + .34*lip + .13*swirls.x + .085*dust.y;
                    tone += .16*lip-.06*mound;
                }
                else if(foam)
                {
                    float bubble = cell.x/(.26+.18*cell.z);
                    float dome = saturate(1-bubble*bubble);
                    h = .08 + dome*(.22+.32*cell.z);
                    tone = .05+.18*swirls.y+.26*dome+.4*(1-smoothstep(.0,.18,abs(bubble-.93)));
                }
                else if(_Pattern==3)
                {
                    h += .31*saturate(.9-1.7*cell.x);
                    tone += .2*cell.z;
                }
                else if(_Pattern==6)
                {
                    h = .68*h+.13*sin(109*q.y+13*swirls.y);
                    tone -= .12;
                }
                Deposit s;
                s.powder = smoothstep(prints || _StainSize > 0 ? -.024 : -.083,.006,d);
                float grit = smoothstep(.50,.92,dust.y)*_Grit*s.powder;
                float pebble = .30*smoothstep(-.004,.030,crumb)*sqrt(lump);
                s.elevation = saturate(max(h*smoothstep(-.003,prints ? .016 : .025,d),pebble)+.076*grit);
                s.density = saturate(smoothstep(-.003,.004,shape)+.46*grit);
                s.value = saturate(tone-.18*(1-rim)+.13*grit);
                s.shadow = max(smoothstep(-.016,.003,d),
                    smoothstep(-.008,.003,crumb)*smoothstep(.13,.33,size)*band);
                // Water loosens fine particles first. The wider sponge leaves a cleaner edge.
                s.erosion = (swirls.x-.5)*.040+(dust.x-.5)*.028;
                s.edge = shape;
                return s;
            }

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 p : TEXCOORD1;
                float2 seed : TEXCOORD2;
                float delta : TEXCOORD3;
            };

            float ContactDelta(Deposit s, float delta)
            {
                float jitter = _Pattern < 3.5 ? 1 : .33;
                return delta + s.erosion*jitter*smoothstep(.02,.10,_Progress);
            }
            float Height(Deposit s, float delta)
            {
                return _Relief*s.elevation*smoothstep(-.008,.034,ContactDelta(s,delta));
            }

            Varyings Vert(float3 vertex : POSITION, float2 contact : TEXCOORD1)
            {
                Varyings o;
                o.seed = Hash22(TransformObjectToWorld(float3(0,0,0)).xz + 17.5)*37;
                o.delta = (_Pattern < 3.5 ? contact.x : contact.y) - _Progress;
                o.p = vertex.xz * (_LastSpot>.5 ? 24 : 1);
                // Flatten back onto the tiles for the final expanding clear pulse.
                float elevation = 0;
                if(_Finish < 0)
                    elevation = Height(Shape(o.p,o.seed),o.delta);
                o.positionWS = TransformObjectToWorld(float3(o.p.x,elevation,o.p.y));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            // The geometric silhouette comes from the grid. Differentiate the
            // continuous height field again per pixel for soft, sub-grid detail.
            float3 SurfaceNormal(float2 p, float height)
            {
                float3 v = float3(p.x,height,p.y);
                float3 n = cross(ddx(v),ddy(v));
                n *= n.y < 0 ? -1 : 1;
                return TransformObjectToWorldNormal(float3(n.x,max(n.y,1e-12),n.z));
            }

            half4 Finish(float radius)
            {
                float r = .10 + .36*(1-(1-_Finish)*(1-_Finish));
                float ring = 1-smoothstep(.005,.013,abs(radius-r));
                float glow = 1-smoothstep(r-.05,r+.02,radius);
                float pulse = saturate(ring+.28*glow)*saturate(1-_Finish*_Finish);
                float sweep = _LastSpot*(1-smoothstep(.025,.48,abs(radius-_Finish*7.8)));
                float alpha = saturate(pulse+.32*sweep);
                clip(alpha-.001);
                return half4(lerp(half3(.10,1,.64),half3(.8,1,.82),sweep),alpha);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float radius = length(i.p);
                if (_Finish >= 0) return Finish(radius);

                Deposit s = Shape(i.p,i.seed);
                float delta = ContactDelta(s,i.delta);
                float left = smoothstep(-.015,.017,delta);
                float wet = _Progress > 0 ? 1-smoothstep(.006,.067,abs(delta)) : 0;
                float sheen = _Progress > 0 ? (1-left)*(1-smoothstep(.00,.116,-delta)) : 0;
                float2 detail = Noise(i.p*168-i.seed);
                float2 fine = Noise(i.p*377+i.seed);
                float pixel = max(length(ddx(i.p)),length(ddy(i.p)));
                float detailFade = 1-smoothstep(.0015,.007,pixel);
                float fineFade = 1-smoothstep(.0007,.003,pixel);
                float grain = ((detail.x-.5)*detailFade + .58*(fine.y-.5)*fineFade)*_Grit;
                float height = Height(s,i.delta)+.00155*grain*left*s.density;
                float3 n = SurfaceNormal(i.p,height);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float under = 1-smoothstep(.0,.035,-s.edge);
                float flecks = smoothstep(.65,.90,detail.x);
                float stray = _Grit * max(.65*s.powder,under)*detailFade*flecks;
                float density = saturate(s.density+.86*stray + s.powder*.32*_Grit);
                half4 artwork = 0;
                if (_StainSize > 0)
                {
                    artwork = SAMPLE_TEXTURE2D(_StainMap, sampler_StainMap, StainUV(i.p));
                    density = artwork.a;
                }
                float body = left*density;
                float contact = left*s.shadow*.42;
                float trail = sheen*.40*max(s.density,s.shadow)*(.70+.30*detail.x);
                float ring = (1-smoothstep(.002,.006,abs(radius-.457)))*_Focus;
                float outline = (1-smoothstep(.001,.006,abs(s.edge+.003)))*_Focus*left;
                float edge = max(ring,.65*outline);
                float alpha = max(max(body,contact),max(edge,trail));
                clip(alpha-.003);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 l = sun.direction;
                float water = saturate(_Wetness+wet*.49);
                float ndl = saturate(.14+.86*dot(n,l));
                float facing = saturate(dot(n,view));
                float fresnel = pow(saturate(1-facing),3);
                float3 halfway = SafeNormalize(view+l);
                float highlight = pow(saturate(dot(n,halfway)),lerp(16,76,water));
                half3 ambient = max(.12,SampleSH(n))*.46;
                half3 incident = sun.color*sun.shadowAttenuation*sun.distanceAttenuation;
                float occlusion = lerp(.64,1,smoothstep(.0,.38,s.elevation));
                half3 albedo = lerp(_Dark.rgb,_Light.rgb,saturate(s.value+.25*grain));
                if (_StainSize > 0)
                {
                    // Retain the room-specific colours of foam, salt, clay and wet prints.
                    albedo = lerp(albedo, artwork.rgb, (_Pattern == 0 || _Pattern == 4) ? .85 : .42);
                }
                half3 color = albedo*(ambient+.68*incident*ndl)*occlusion;
                color += half3(.32,.20,.09)*pow(saturate(detail.y),7)*_Grit*detailFade;
                color *= 1-.32*wet;
                color += incident*highlight*(.027+.43*water*water);
                color += half3(.65,.85,1)*fresnel*(.026+.29*water);
                if (_Pattern==5)
                {
                    float film = pow(saturate(1-facing),1.7);
                    color = lerp(color,half3(.26,.64,.93),.18);
                    color += half3(.45,.36,.54)*film + .39*pow(saturate(dot(halfway,n)),90);
                }
                if (_Pattern==3)
                    color += .67*pow(saturate(detail.x+.04),10)*detailFade*ndl;

                half3 soilShadow = _Dark.rgb*.26;
                color = lerp(soilShadow,color,saturate(body/max(.001,alpha)));
                color = lerp(color,half3(.42,.85,.95),saturate(trail/max(.001,alpha)));
                color = lerp(color,half3(.40,1,.71),saturate(edge/max(.001,alpha)));
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
}
