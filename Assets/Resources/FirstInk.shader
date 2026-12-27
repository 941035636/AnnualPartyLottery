Shader "AnnualPartyLottery/FirstInk"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // X is time since the host's click, Y is the offset into FirstWeave.
            float4 _Beat;
            struct App {
                float4 vertex : POSITION;
                float4 pen : TEXCOORD0;
                float4 path : TEXCOORD1;
            };
            struct Frame {
                float4 pos : SV_POSITION;
                float4 ink : TEXCOORD0;
                float4 brush : TEXCOORD1;
                float4 colour : COLOR;
            };
            float hash(float2 p)
            {
                float3 k=frac(p.xyx*float3(.1031,.1030,.0973));
                k+=dot(k,k.yzx+33.33);
                return frac((k.x+k.y)*k.z);
            }
            float grain(float2 p)
            {
                float2 cell=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),
                    lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            float bell(float x) { return exp(-x*x); }
            // FirstWeave, Studio/stage.glsl. Centred pixels, positive Y up.
            float reelY(float x, float film)
            {
                return -75. - 65.*sin((960.+x)/248. + .6*film);
            }
            float3 metal(float lane)
            {
                return lane<.5 ? float3(1.,.84,.50) :
                    lane<1.5 ? float3(1.,.60,.13) : float3(1.,.30,.056);
            }
            float braidY(float x, float lane, float f)
            {
                float arch=sin(.0037*(x+470.)-1.48*f+lane*.58);
                float y=48.+(1.-lane)*128.+105.*arch;
                return lerp(y,reelY(x,f),smoothstep(1.48,2.93,f));
            }
            float2 threadPoint(float2 home,float2 dir,float2 r,float f,float age)
            {
                float lane=clamp(floor(1.5-home.y/115.),0.,2.);
                float a=saturate(age);
                float x=home.x*.84+(r.x-.5)*360.+222.*a;
                float y=braidY(x,lane,f)+(r.y-.5)*44.;
                float2 bend=dir*85.+float2(15.+r.y*108.,68.*sin(home.x*.012+r.x*5.));
                return lerp(home,float2(x,y),a*a*(3.-2.*a))+bend*(a*(1.-a)*2.);
            }
            Frame vert(App v)
            {
                Frame o;
                float t=_Beat.x;
                float kind=v.vertex.z, seed=v.pen.w;
                float2 r=float2(hash(float2(seed,.1)),hash(float2(1.1,seed)));
                float2 dir=v.path.xy, normal=float2(-dir.y,dir.x);
                float u=v.pen.x, across=v.pen.y;
                float2 p=v.vertex.xy;
                float arrival=t-v.path.z, depart=t-v.path.w;
                float scale=1.+.05*smoothstep(2.24,3.97,t);
                float2 anchor=p*scale;
                float2 xy=anchor;
                o.brush=float4(u,across,seed,kind);
                o.ink=float4(p,arrival,depart);
                o.colour=float4(1,1,1,1);
                if(kind<1.5)
                {
                    float radius=v.pen.z;
                    float tooth=.33*sin(49.*u+seed)+.26*sin(17.*u+seed);
                    xy+=normal*(across*(radius*1.42+.55)+tooth);
                    xy+=(dir*20.+float2(34.,11.))*smoothstep(-.09,.29,depart);
                    o.ink.xy=xy;
                }
                else if(kind<2.5)
                {
                    float tail=(1.-u)*(.25+.22*r.y);
                    float age=(depart+.09-tail)/(.91+.24*r.y);
                    float2 a=threadPoint(anchor,dir,r,_Beat.y-tail,age);
                    float2 b=threadPoint(anchor,dir,r,_Beat.y-tail+.012,age+.012);
                    float2 d=b-a;
                    float2 side=float2(-d.y,d.x)*rsqrt(.00001+dot(d,d));
                    xy=a+side*(across*(1.25+2.2*r.x)*(.23+.77*u));
                    float glow=smoothstep(.01,.19,age)*(1.-smoothstep(.76,1.13,age));
                    o.colour=float4(1.,.45+.37*r.y,.09+.27*r.y,glow*(.39+.49*r.x)*u*u);
                }
                else if(kind<3.5)
                {
                    float2 uv=float2(2.*u-1.,across);
                    float age=(depart+.14-.17*r.x)/(.92+.34*r.y);
                    float sheen=bell((t-3.41-.00045*p.x)*7.4);
                    float2 wind=float2(cos(seed),sin(2.1*seed));
                    float2 offset=wind*105.*(1.-smoothstep(-.54,.19,arrival))+normal*(3.+r.x*r.x*37.);
                    xy=threadPoint(anchor,dir,r,_Beat.y,age)+offset*(1.-smoothstep(-.12,.47,age));
                    xy+=wind*(sin(saturate(age)*3.14159)*51.+sin(seed+1.9*t)*3.);
                    float glint=step(.971,r.x)*sheen;
                    xy+=uv*(1.22+1.7*r.y+glint*13.+.6*sheen);
                    float fade=smoothstep(-.56,.21,arrival)*(1.-smoothstep(.72,1.1,age));
                    o.colour=float4(1.,.61+.24*r.x,.15+.26*r.x,
                        fade*(.31+.64*r.y)*(.26+.46*sheen+.42*smoothstep(-.1,.1,age)+glint));
                }
                else
                {
                    // The moving front and the following strands share the same
                    // parametric curve, including the backward extension to the left.
                    float f=_Beat.y;
                    float lane=kind<4.5 ? v.path.x : seed;
                    float age=f-.24-.17*lane;
                    float front=lerp(anchor.x,1070.,smoothstep(.20,1.72,age));
                    // Unwind back along the bar as the ink lifts. Ease the tail
                    // off the left edge only after the paper is clear.
                    float2 heel=v.path.yz*scale;
                    float back=lerp(anchor.x,heel.x,smoothstep(.43,.97,age));
                    back=lerp(back,-1120.,smoothstep(.97,1.56,age));
                    float x=lerp(back,front,kind<4.5 ? u : 1.);
                    float bar=lerp(anchor.y,heel.y,saturate((anchor.x-x)/max(1.,anchor.x-heel.x)));
                    float root=smoothstep(0.,260.,x-anchor.x);
                    float y=lerp(bar,braidY(x,lane,f),max(root,smoothstep(.76,1.28,age)));
                    float life=smoothstep(.01,.26,age)*(1.-smoothstep(2.36,3.58,f));
                    if(kind<4.5)
                    {
                        float loose=smoothstep(0.,.64,age)*(1.-smoothstep(1.81,3.05,f));
                        float fan=sin(3.14159*u)*loose;
                        float twirl=sin(x*.0074-4.*f+lane*1.23+seed*1.8);
                        float spread=(twirl*27.+(r.y-.5)*24.)*fan;
                        float width=seed<.5 ? 32. : seed<1.5 ? 7. : 1.3+1.8*r.x;
                        float taper=smoothstep(0.,min(134.,max(1.,.23*(front-back))),x-back);
                        width*=.12+.88*taper;
                        xy=float2(x,y+(seed<1.5 ? 0. : spread)+across*width);
                        float shimmer=.62+.38*cos(x*.014-6.5*f+3.*seed);
                        float strength=seed<.5 ? .30 : seed<1.5 ? .84 : (.34+.48*shimmer)*fan;
                        float3 c=seed<.5 ? float3(1.,.16,.016) : metal(lane)+.2*shimmer;
                        o.colour=float4(c,life*strength*taper);
                    }
                    else
                    {
                        float2 uv=float2(2.*u-1.,across);
                        xy=float2(x,y)+uv*float2(122.,83.)*(.75+.25*life);
                        o.colour=float4(metal(lane),life);
                    }
                }
                o.pos=float4(xy/float2(960.,540.)*float2(1,_ProjectionParams.x),.5,1.);
                return o;
            }

            float4 frag(Frame i):SV_Target
            {
                float t=_Beat.x;
                float u=i.brush.x, across=i.brush.y, seed=i.brush.z;
                if(i.brush.w>1.5)
                {
                    float2 uv=float2(2.*u-1.,across);
                    float a=bell(across*2.04);
                    if(i.brush.w>4.5 && i.brush.w<5.5)
                    {
                        float rad=length(uv*float2(1.47,1.));
                        float core=bell(13.*rad);
                        float ray=bell(55.*uv.y)*bell(2.6*uv.x)+bell(79.*uv.x)*bell(3.8*uv.y);
                        float3 light=float3(1.,.29,.022)*.52*bell(3.*rad)
                            +float3(1.,.69,.21)*(.67*ray+1.1*bell(8.*rad))
                            +float3(1.,.95,.73)*1.3*core;
                        return float4(light*i.colour.a,0.);
                    }
                    if(i.brush.w>2.5 && i.brush.w<3.5)
                        a=bell(2.26*length(uv))+.24*(bell(10.*across)*bell(2.*uv.x)+bell(10.*uv.x)*bell(2.*across));
                    float power=a*i.colour.a;
                    return float4(i.colour.rgb*power,.5*power);
                }
                float2 p=i.ink.xy;
                float lag=i.ink.z, peeling=i.ink.w;
                float2 st=float2(u*11.+seed,across*14.);
                float tooth=grain(st*.55), paper=hash(floor(p));
                float scratch=grain(float2(st.x*.48,st.y*2.04+sin(u*12.)*.63));
                float gold=smoothstep(2.50,2.91,t-p.x*.00012+.12*(tooth-.5));
                float d=abs(across)*1.42+.10*(tooth-.48)+.07*(paper-.5);
                float border=1.-smoothstep(.9,1.035,d);
                float laid=smoothstep(-.13,.21,lag+.19*(scratch-.5));
                float lift=1.-smoothstep(-.08,.23,peeling+.4*(scratch-.54));
                float trace=bell((d-.82)*11.);
                float filament=smoothstep(.59,.87,scratch);
                float ink=lerp(.066+.28*trace+.14*filament,.99,gold);
                ink*=1.-smoothstep(.76,.94,scratch)*(.13+.57*smoothstep(.41,.98,d));
                float a=border*laid*lift*ink;
                float relief=.60+.25*cos(p.y*.037+.006*p.x+.3*sin(seed))-.17*across;
                float facet=.58*grain(p*.041)+.42*grain(p*.116);
                float shade=saturate(relief+.45*(facet-.5)+.22*(scratch-.47)+.22*(paper-.5)-.22*d*d);
                float sweep=bell((p.x+.5*p.y-88.*across-2300.*(t-3.41))/139.);
                float3 c=lerp(float3(.63,.17,.024),float3(1.19,.92,.5),shade);
                c+=float3(1.,.85,.53)*(.38*trace+.11*filament+.56*sweep+.32*bell((peeling+.02)*10.));
                // The twin curled strokes catch light as the highlight crosses 羊.
                float horn=step(2.5,seed)*step(seed,4.5)*bell((t-3.30-.23*u)*9.);
                c+=float3(.56,.40,.17)*horn*(.5+filament);
                // One sweep along each bar of 三, meeting its travelling tip.
                float flash=step(seed,2.5)*bell((t-4.-.17*seed-.29*u)*8.);
                c=lerp(c,metal(seed)*(1.26+.42*trace+.28*scratch),flash);
                float halo=(.068+.24*flash+.13*horn+.09*sweep)*bell((d-.93)*3.)*laid*lift*gold;
                return float4(c*a+float3(1.,.41,.05)*halo,a);
            }
            ENDCG
        }
    }
}
