Shader "AnnualPartyLottery/GateInk"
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

            // X is time since the host's click, Y is the offset into FiveGates.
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
            // Coordinates and seconds match Studio/Gates/stage.glsl (reel).
            float2 silk(float x, float film)
            {
                return float2(x, -75. - 65.*sin((960.+x)/248. + .6*film));
            }
            float2 sourcePoint(float k)
            {
                // Foot of 五, left stroke of 福, both sides of 临, hook of 门.
                if (k < .5) return float2(-692.,-116.);
                if (k < 1.5) return float2(-304.,-23.);
                if (k < 2.5) return float2(62.,-10.);
                if (k < 3.5) return float2(327.,-118.);
                return float2(747.,-36.);
            }
            float2 knot(float k, float t)
            {
                float g=k-2.;
                float f=t-3.8;
                float w=smoothstep(.08+.073*abs(g),1.41+.07*abs(g),f);
                float2 p=sourcePoint(k)*1.043;
                float2 dest=silk(g*324.+46.*(f-1.6),f);
                return lerp(p,dest,w)+float2(g*32.,194.-42.*abs(g))*(4.*w*(1.-w));
            }
            float2 threadPoint(float2 home,float2 dir,float2 r,float t,float age)
            {
                float k=clamp(floor(home.x/332.+2.5),0.,4.);
                float2 centre=knot(k,t);
                float a=saturate(age);
                float x=centre.x+(r.x-.5)*398.;
                float2 dst=silk(x,t-3.8);
                dst.y+=sin(x*.013+r.y*6.+t*2.)*27.+(r.y-.5)*38.;
                float2 bend=dir*(99.+97.*r.x)+float2((r.y-.5)*158.,86.*sin(home.x*.014+r.x*4.));
                return lerp(home,lerp(centre,dst,smoothstep(.41,1.,a)),a*a*(3.-2.*a))
                    +bend*(a*(1.-a)*1.6);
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
                float scale=1.+.043*smoothstep(2.24,3.97,t);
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
                    xy+=(dir*37.+float2(12.,13.))*smoothstep(-.09,.29,depart);
                    o.ink.xy=xy;
                }
                else if(kind<2.5)
                {
                    float tail=(1.-u)*(.25+.22*r.y);
                    float age=(depart+.09-tail)/(.91+.24*r.y);
                    float2 a=threadPoint(anchor,dir,r,t-tail,age);
                    float2 b=threadPoint(anchor,dir,r,t-tail+.012,age+.012);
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
                    xy=threadPoint(anchor,dir,r,t,age)+offset*(1.-smoothstep(-.12,.47,age));
                    xy+=wind*(sin(saturate(age)*3.14159)*51.+sin(seed+1.9*t)*3.);
                    float glint=step(.971,r.x)*sheen;
                    xy+=uv*(1.22+1.7*r.y+glint*13.+.6*sheen);
                    float fade=smoothstep(-.56,.21,arrival)*(1.-smoothstep(.72,1.1,age));
                    o.colour=float4(1.,.61+.24*r.x,.15+.26*r.x,
                        fade*(.31+.64*r.y)*(.26+.46*sheen+.42*smoothstep(-.1,.1,age)+glint));
                }
                else if (kind>5.5)
                {
                    // The five moving knots weave the same centreline as FiveGates.
                    // Frames may arrive late on an integrated GPU. Fade into the
                    // movie over its first three seconds without waiting for decode.
                    float f=_Beat.y;
                    float x=2000.*(u-.5);
                    float2 reel=silk(x,f);
                    float k=clamp(floor((x-46.*(f-1.6))/324.+2.5),0.,4.);
                    float2 head=knot(k,t);
                    float dist=abs(x-head.x);
                    float spread=smoothstep(.69,1.64,f);
                    float weave=smoothstep(.76,1.51,f-.00074*dist)*(1.-smoothstep(1.94,3.05,f));
                    float reach=1.-smoothstep(66.+spread*215.,220.+spread*220.,dist);
                    float ripples=sin(x*.006+2.7*f)+.85*cos(x*.0041-1.55*f);
                    float width=seed<1.?29.:seed<3.?10.:1.35+1.95*r.x;
                    float dy=(r.y-.5)*61.*ripples+sin(3.3*f+u*16.+r.x*5.)*19.;
                    float shift=seed<1.?0.:dy*spread;
                    float pull=bell(dist/105.)*(1.-smoothstep(.84,1.59,f));
                    xy=float2(x,lerp(reel.y,head.y,pull)+shift+across*width);
                    float flow=.54+.46*sin(x*.009-4.3*t+seed*3.);
                    float3 c=seed<3.?float3(.96,.104,.018):float3(1.,.52+.28*r.x,.13);
                    o.colour=float4(c,weave*reach*(seed<1.?.34:seed<3.?.27:.28+.45*flow));
                }
                else
                {
                    float k=seed;
                    float born=3.53+.086*abs(k-2.);
                    float life=smoothstep(born,born+.32,t)*(1.-smoothstep(5.12,5.8,t));
                    if(kind<4.5)
                    {
                        float at=t-(1.-u)*.54;
                        float2 a=knot(k,at);
                        float2 d=knot(k,at+.013)-a;
                        xy=a+float2(-d.y,d.x)*rsqrt(.001+dot(d,d))*across*(1.+7.*u);
                        o.colour=float4(1.,.52,.11,life*u*u*.93);
                    }
                    else
                    {
                        float2 uv=float2(2.*u-1.,across);
                        xy=knot(k,t)+uv*float2(122.,83.)*(.7+.3*life);
                        o.colour=float4(1.,.65,.21,life);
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
                float scratch=grain(float2(st.x*.69,st.y*1.81+sin(u*12.)*.9));
                float gold=smoothstep(2.41,2.89,t-p.x*.00014+.12*(tooth-.5));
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
                float halo=(.068+.09*sweep)*bell((d-.93)*3.)*laid*lift*gold;
                return float4(c*a+float3(1.,.41,.05)*halo,a);
            }
            ENDCG
        }
    }
}
