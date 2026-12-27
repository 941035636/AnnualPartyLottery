Shader "AnnualPartyLottery/StarInkRiver"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Presentation clock and RiverJourney time, in seconds. Screen origin is centre, Y up.
            float4 _Beat;
            struct Input
            {
                float4 vertex:POSITION;
                float4 pen:TEXCOORD0;
                float4 path:TEXCOORD1;
            };
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float4 ribbon:TEXCOORD0;
                float4 ink:TEXCOORD1;
                float4 light:TEXCOORD2;
            };
            float hash(float2 p)
            {
                float3 k=frac(p.xyx*float3(.1031,.1030,.0973));
                k+=dot(k,k.yzx+33.33);
                return frac((k.x+k.y)*k.z);
            }
            float noise2(float2 p)
            {
                float2 g=floor(p), f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),
                            lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
            }
            float bell(float a) { return exp(-a*a); }
            float2 side(float2 d) { return float2(-d.y,d.x)*rsqrt(1e-6+dot(d,d)); }
            // First bend and fixed lens from Studio/River/valley.py.
            float2 water(float z)
            {
                float x=4.5-8.5*cos((z-5.)*.314159265);
                return float2(x,.2859522*z-3.25703)*(1150./(.9582439*z+.972237));
            }
            float dropAt(float id) { return 4.18+.20*(id-1.); }
            float dock(float id) { return 5.25+(id-1.)*.86; }
            float2 fall(float2 home, float id, float age)
            {
                float u=saturate(age);
                float2 b=water(dock(id));
                // Slip beneath the bottom stroke of 星, then turn towards the river.
                float2 a=home+float2(id<1.5 ? -183. : (id<2.5 ? -53. : 21.),-326.+89.*id);
                float2 c=b+float2(570.-134.*id,18.+7.*id);
                float q=1.-u;
                return home*(q*q*q)+3.*u*q*(a*q+c*u)+b*(u*u*u);
            }
            float2 stream(float2 home, float2 dir, float2 r, float id, float age)
            {
                float f=saturate(age);
                if(id>0.)
                {
                    float2 h=lerp(home,float2(id==2. ? -347. : -323.,268.-id*99.),smoothstep(0.,.52,f));
                    return fall(h,id,age)+float2((r.y-.5)*74.,(r.x-.5)*48.)*sin(3.14159*f);
                }
                float z=clamp(5.42+(home.x+808.)*.00318+(r.x-.5)*1.18,5.,11.1);
                float2 b=water(z+max(0.,age-.68)*1.67);
                float2 eddy=dir*(40.+88.*r.x) + float2(-105.-.17*home.x,56.+122.*r.y);
                float2 wind=float2(38.*(r.y-.5),65.*(r.x-.5));
                return lerp(home,b+wind*f,f*f*(3.-2.*f))+eddy*(3.2*f*(1.-f));
            }
            float4 sparkle(float2 uv,float4 c)
            {
                float halo=bell(2.1*length(uv));
                float ray=bell(23.*uv.x)*bell(2.*uv.y)+bell(19.*uv.y)*bell(2.6*uv.x);
                float pointLight=bell(8.*length(uv))+.34*ray+.12*halo;
                float s=pointLight*c.a;
                return float4(c.rgb*s,saturate(.46*s));
            }

            Pixel vert(Input v)
            {
                Pixel o;
                float t=_Beat.x;
                float2 p=v.vertex.xy;
                float kind=v.vertex.z, seed=v.pen.w, u=v.pen.x, w=v.pen.y;
                float2 rand=float2(hash(float2(seed,.32)),hash(float2(.95,seed)));
                float2 dir=v.path.xy, normal=float2(-dir.y,dir.x);
                float2 uv=float2(2.*u-1.,w);
                float2 home=p*(1.+.043*smoothstep(2.24,3.97,t));
                float2 xy=home;
                float id=max(0.,-v.path.w);
                float depart=t-(id>0. ? dropAt(id) : v.path.w);
                float born=t-v.path.z;
                o.light=1.;
                o.ribbon=float4(u,w,seed,kind);
                o.ink=float4(p,born,depart);
                if(kind<.5)
                {
                    xy=uv*float2(960.,540.);
                }
                else if(kind<1.5)
                {
                    float tug=smoothstep(-.02,.32,depart);
                    float r=v.pen.z*1.43+.45;
                    float fibre=sin(u*19.+seed)*.48+.23*sin(u*45.+seed*.4);
                    xy+=normal*(w*r+fibre);
                    if(id>0.)
                        xy=fall(lerp(xy,float2(id==2. ? -347. : -323.,268.-id*99.),tug),id,depart/.82);
                    else
                        xy+=(dir*33.+float2(-44.,-47.))*tug;
                    o.ink.xy=xy;
                }
                else if(kind<2.5)
                {
                    float tail=(1.-u)*(.34+.29*rand.y);
                    float age=(depart+.065-tail)/(id>0. ? .82 : .83+.32*rand.x);
                    float2 a=stream(home,dir,rand,id,age);
                    float2 b=stream(home,dir,rand,id,age+.009);
                    xy=a+side(b-a)*w*(.4+1.92*u+.8*rand.x);
                    float active=smoothstep(0.,.18,age)*(1.-smoothstep(.74,1.19,age));
                    o.light=float4(1.,.54+.37*rand.y,.16+.35*rand.y,active*u*u*(.3+.43*rand.x));
                }
                else if(kind<3.5)
                {
                    float age=(depart+.11-.16*rand.y)/(id>0. ? .82 : .84+.4*rand.x);
                    float wave=bell((t-3.34-.00064*p.x+.00024*p.y)*6.);
                    float2 loose=float2(cos(seed),sin(seed*2.1));
                    float2 dust=loose*(96.*(1.-smoothstep(-.76,.12,born))+3.2*sin(seed+1.21*t));
                    dust+=normal*(1.6+rand.y*rand.y*37.);
                    xy=stream(home,dir,rand,id,age)+dust*(1.-smoothstep(-.08,.58,age));
                    xy+=loose*sin(3.14159*saturate(age))*21.;
                    float glint=step(.962,rand.x);
                    float power=smoothstep(-.62,.14,born)*(1.-smoothstep(.71,1.13,age));
                    float twinkle=.5+.5*sin(4.3*t+seed*8.65);
                    power*=.26+.49*wave+.51*smoothstep(-.06,.13,age)+glint*(.16+wave+.45*twinkle);
                    xy+=uv*(3.7+6.*rand.y+glint*(12.+21.*wave+9.*twinkle));
                    o.light=float4(1.,.65+.3*rand.x,.25+.41*rand.x,power);
                }
                else if(kind<6.5)
                {
                    float elapsed=t-dropAt(seed);
                    float age=elapsed/.82;
                    float active=smoothstep(-.04,.11,age)*(1.-smoothstep(.94,1.22,age));
                    if(kind<4.5)
                    {
                        float past=age-(1.-u)*.64;
                        float2 a=fall(home,seed,past);
                        float2 b=fall(home,seed,past+.007);
                        xy=a+side(b-a)*w*(2.+14.*u);
                        o.light=float4(1.,.74,.32,active*u*smoothstep(-.04,.06,past));
                    }
                    else if(kind<5.5)
                    {
                        xy=fall(home,seed,age)+uv*(68.+52.*bell((age-1.)*9.));
                        o.light=float4(1.35,1.14,.74,active*2.);
                    }
                    else
                    {
                        float a=saturate((elapsed-.81)/.72);
                        float radius=(7.+168.*a*(2.-a))*(1.2-seed*.096);
                        xy=water(dock(seed))+uv*float2(radius,radius*.19);
                        o.light=float4(1.,.66,.19,smoothstep(.0,.11,a)*(1.-smoothstep(.11,.93,a)));
                    }
                }
                else if(kind>7.5)
                {
                    float dt=t-dropAt(seed)-.82;
                    float z=dock(seed)+u*(11.9-dock(seed));
                    float2 a=water(z), b=water(z+.016);
                    float3 strand=float3(16.*sin(6.1*u+seed*2.36),3.*sin(14.*u-3.*dt),1.);
                    float2 n=side(b-a);
                    xy=a+n*(strand.x*smoothstep(0.,.25,u)+strand.y+strand.z*w*(22.-10.*u));
                    float travel=dt-u*(1.19-.075*seed);
                    float strength=smoothstep(-.04,.034,travel)*(1.-smoothstep(.02,.55,travel));
                    o.light=float4(1.,.69,.26,strength*(1.-smoothstep(.77,1.,u)));
                }
                else
                {
                    float q=hash(float2(seed,.7));
                    float z=q*q;
                    float2 h=(rand-.5)*float2(2020.,1160.);
                    xy=h+float2(-.16*h.y,.085*h.x)*.28*t*(.37+z);
                    xy.y+=9.*sin(seed+.7*t);
                    float pulse=.61+.39*sin(1.8*seed+(1.1+z)*t);
                    float bright=step(.964,q);
                    xy+=uv*(3.7+7.*z+bright*17.*pulse);
                    float a=smoothstep(.1,1.53,t)*(1.-smoothstep(4.14,5.88,t));
                    o.light=float4(1.,.82+.13*z,.52+.35*z,a*(.28+.55*z+.37*bright)*pulse);
                }
                o.pos=float4(xy/float2(960.,540.)*float2(1,_ProjectionParams.x),.5,1.);
                return o;
            }
            float4 frag(Pixel i):SV_Target
            {
                float u=i.ribbon.x,w=i.ribbon.y,key=i.ribbon.z,kind=i.ribbon.w;
                float2 uv=float2(2.*u-1.,w);
                float t=_Beat.x;
                if(kind<.5)
                {
                    // A broad, fine wash. Let the low folds of the original red silk show through.
                    float veil=smoothstep(.02,1.76,t)*(1.-smoothstep(4.27,5.98,t));
                    float blue=smoothstep(-.93,.51,uv.y+.12*uv.x);
                    float sky=bell((uv.y-.21*uv.x+.05+.14*sin(3.7*uv.x)) * 2.85);
                    float a=(.28+.68*blue)*veil;
                    float3 c=lerp(float3(.16,.038,.053),float3(.012,.068,.117),blue);
                    c+=float3(.028,.072,.084)*sky;
                    return float4(c*a,a);
                }
                if(kind>1.5)
                {
                    if(kind>7.5)
                    {
                        float a=(.31*bell(2.7*w)+.81*bell(w*12.5))*i.light.a;
                        return float4(i.light.rgb*a,.14*a);
                    }
                    if(kind<2.5)
                    {
                        float a=bell(2.22*w)*i.light.a;
                        return float4(i.light.rgb*a,.42*a);
                    }
                    if(kind>3.5 && kind<4.5)
                    {
                        float hot=bell(w*10.);
                        float a=(hot+.36*bell(w*2.26))*i.light.a;
                        return float4((i.light.rgb+float3(.0,.18,.41)*hot)*a,.55*a);
                    }
                    if(kind>5.5 && kind<6.5)
                    {
                        float r=length(uv);
                        float a=(bell(41.*(r-.8))+.28*bell(21.*(r-.6))+.24*bell(3.2*r))*i.light.a;
                        return float4(i.light.rgb*a,.4*a);
                    }
                    return sparkle(uv,i.light);
                }
                float2 p=i.ink.xy;
                float2 st=float2(11.*u+key,14.*w);
                float tooth=noise2(st*.47);
                float fibre=noise2(float2(st.x*.72,st.y*1.77+.82*sin(u*12.)));
                float d=abs(w)*1.43+.13*(tooth-.48)+.082*(hash(floor(p))-.5);
                float edge=1.-smoothstep(.88,1.052,d);
                float bloom=bell((d-.81)*9.2);
                float foil=smoothstep(.57,.9,fibre);
                float draw=smoothstep(-.16,.29,i.ink.z+.23*(fibre-.45));
                float gold=smoothstep(2.79,3.36,t-.00037*p.x+.14*(tooth-.5));
                float lift=1.-smoothstep(-.08,.28,i.ink.w+.39*(fibre-.53));
                float grain=lerp(.109+.42*bloom+.18*foil,.97,gold);
                grain*=1.-smoothstep(.72,.96,fibre)*(.11+.54*smoothstep(.34,.98,d));
                float a=draw*edge*grain*lift;
                float silk=.5+.26*cos(.029*p.y+.004*p.x+.43*sin(key))-.14*w;
                float caustic=noise2(.032*p+float2(.1*t,.34*t));
                float shift=saturate(silk+.42*(caustic-.51)+.19*(fibre-.42));
                float sweep=bell((p.x-100.*w+p.y*.48-1560.*(t-3.34))/148.);
                float3 c=lerp(float3(.65,.31,.074),float3(1.11,.98,.69),shift);
                float flowing=bell((.5-frac(u*1.4-.59*t+.25*key+.19*w))*10.);
                c+=float3(.094,.125,.16)*flowing*gold;
                c+=float3(1.,.91,.66)*(.24*bloom+.09*foil+.63*sweep+.35*bell((i.ink.w+.01)*10.));
                float rim=bell((d-.94)*3.)*(.092+.13*sweep)*draw*lift*gold;
                return float4(c*a+float3(1.,.59,.18)*rim,a);
            }
            ENDCG
        }
    }
}
