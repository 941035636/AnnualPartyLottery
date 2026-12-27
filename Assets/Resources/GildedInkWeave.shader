Shader "AnnualPartyLottery/GildedInkWeave"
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

            // X is time since the host's click, Y is the offset into PlaqueJourney.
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
            // Same upside-down hem and perspective as Studio/Plaques/satin.vert's strip 0.
            float2 hem(float x,float t)
            {
                float phase=x/307.-.96*t;
                float breadth=(4.+126.*smoothstep(1.45,3.34,t))*(.89+.15*cos(1.6*phase+.2*t));
                return float2(x,-60.-144.*sin(phase)+.14*x+.97*breadth);
            }
            float2 fly(float2 home, float2 dir, float time, float2 seed, float age)
            {
                float x=home.x*.90 + (seed.x-.5)*394.+89.*(time-2.42);
                float2 end=hem(x,time);
                float u=saturate(age);
                float2 bend=dir*(97.+153.*seed.x) + float2(206.-130.*seed.y,
                    118.*sin(.009*home.x + seed.x*3.)+84.*(seed.y-.5));
                return lerp(home,end,u*u*(3.-2.*u))+bend*(u*(1.-u)*(2.3-1.42*u));
            }
            Frame vert(App v)
            {
                Frame o;
                float t=_Beat.x;
                float kind=v.vertex.z, seed=v.pen.w;
                float2 random=float2(hash(float2(seed,.1)),hash(float2(1.1,seed)));
                float2 dir=v.path.xy;
                float2 normal=float2(-dir.y,dir.x);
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
                    float r=v.pen.z;
                    float fibre=sin(49.*u+seed)*.28+sin(17.*u+seed)*.35;
                    xy+=normal*(across*(r*1.42+.5)+fibre);
                    float k=smoothstep(-.08,.32,depart);
                    xy+=(dir*48.+float2(31.,8.))*k;
                    o.ink.xy=xy;
                }
                else if(kind<2.5)
                {
                    // Each ribbon is a short history of the same departing gold filament.
                    float tail=(1.-u)*(.31+.43*random.y);
                    float age=(depart+.11-tail)/(.89+random.y*.34);
                    float clock=_Beat.y-tail;
                    float2 a=fly(anchor,dir,clock,random,age);
                    float2 b=fly(anchor,dir,clock+.009,random,age+.01);
                    float2 d=b-a;
                    float2 side=float2(-d.y,d.x)*rsqrt(.000001+dot(d,d));
                    float width=(.74+1.15*random.x)*(.38+.81*u);
                    xy=a+side*(across*width*1.65);
                    float vel=smoothstep(0.,.19,age)*(1.-smoothstep(.72,1.18,age));
                    o.colour=float4(1.,.52+.31*random.y,.17+.24*random.y,
                        vel*(.42+.58*random.x)*u*u);
                }
                else
                {
                    // Scattered leaf catches light before the pen lands, then lifts off with it.
                    float2 uv=float2(2.*u-1.,across);
                    float inAir=1.-smoothstep(-.62,.18,arrival);
                    float age=(depart+.19-.22*random.x)/(.90+.48*random.y);
                    float flare=bell((t-3.47-.00052*p.x)*6.);
                    float a=sin(2.1*seed);
                    float2 offset=float2(cos(seed),a);
                    float2 from=120.*inAir*offset+normal*(3.+random.x*random.x*48.);
                    xy=fly(anchor,dir,_Beat.y,random,age)+from*(1.-smoothstep(-.12,.42,age));
                    xy+=offset*(sin(saturate(age)*3.14159)*52.+sin(seed+1.9*t)*4.);
                    float intensity=(.35+.65*random.y)*smoothstep(-.68,.17,arrival)*(1.-smoothstep(.71,1.11,age));
                    float glint=step(.97,random.x)*flare;
                    float radius=1.36+1.7*random.y+glint*11.+.76*flare;
                    xy+=uv*radius;
                    o.colour=float4(1.,.63+.24*random.x,.16+.25*random.x,
                        intensity*(.27+.49*flare+.45*smoothstep(-.1,.1,age)+glint));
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
                    float v=across;
                    float a=bell(v*2.04);
                    if(i.brush.w>2.5)
                    {
                        float x=2.*u-1.;
                        a=bell(2.16*length(float2(x,v)))+.28*(bell(9.*v)*bell(1.9*x)+bell(9.*x)*bell(1.9*v));
                    }
                    float power=a*i.colour.a;
                    return float4(i.colour.rgb*power,.52*power);
                }
                float2 p=i.ink.xy;
                float lag=i.ink.z, peeling=i.ink.w;
                float2 st=float2(u*11.+seed,across*14.);
                float tooth=grain(st*.55);
                float paper=hash(floor(p));
                float scratch=grain(float2(st.x*.69,st.y*1.81+sin(u*12.)*.9));
                float gold=smoothstep(2.55,3.17,t-p.x*.00025+.18*(tooth-.5));
                float d=abs(across)*1.43+.12*(tooth-.48)+.08*(paper-.5);
                float border=1.-smoothstep(.88,1.04,d);
                float open=smoothstep(-.15,.26,lag+.24*(scratch-.5));
                float lift=1.-smoothstep(-.10,.27,peeling+.44*(scratch-.54));
                float trace=bell((d-.81)*9.);
                float filament=smoothstep(.57,.88,scratch);
                float ink=lerp(.094+.32*trace+.20*filament,.985,gold);
                ink*=1.-smoothstep(.75,.93,scratch)*(.17+.55*smoothstep(.4,.98,d));
                float a=border*open*lift*ink;
                float bounce=.49+.30*cos(.031*p.y+.004*p.x+.41*sin(seed))-.21*across;
                float facet=.6*grain(p*.038)+.4*grain(p*.103);
                float shade=saturate(bounce+.33*(facet-.46)+.28*(scratch-.4)+.2*(paper-.5));
                float sweep=bell((p.x-104.*across-1920.*(t-3.47)+p.y*.67)/148.);
                float3 c=lerp(float3(.68,.20,.035),float3(1.14,.92,.54),shade);
                c+=float3(1.,.84,.55)*(.30*trace+.145*filament+.50*sweep+.28*bell((peeling+.026)*9.));
                float halo=(.085+.10*sweep)*bell((d-.9)*3.)*open*lift*gold;
                return float4(c*a+float3(1.,.43,.06)*halo,a);
            }
            ENDCG
        }
    }
}
