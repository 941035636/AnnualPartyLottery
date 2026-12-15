Shader "AnnualPartyLottery/GalaOutput"
{
    Properties
    {
        _MainTex ("Stage Output", 2D) = "black" {}
        _EnergyBloom ("Local HDR Bloom", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _EnergyBloom;
            float4 _Cue, _Flow, _StagePose, _Nodes[5];
            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            float3 Bright(float2 uv)
            {
                return max(0, tex2D(_MainTex, uv).rgb - .67);
            }
            float3 flare(float2 p, float strength)
            {
                float d = length(p);
                float3 gold = float3(1,.59,.115);
                float edge = exp(-abs(p.y)*96-abs(p.x)*1.75);
                return strength * (gold * (exp(-d*4.8)*1.46 + exp(-d*1.85)*.32)
                    + float3(1,.99,.82) * (exp(-d*d*116)*2.62 + .69*edge));
            }

            float3 cores(float2 px)
            {
                float3 c = 0;
                [unroll] for(int j=0;j<5;j++)
                {
                    float4 node = _Nodes[j];
                    float2 q = (px-node.xy)/max(1,node.z);
                    float d = length(q);
                    float phase = frac((_StagePose.w-j)/2.5+.5)-.5;
                    float current = exp(-abs(phase)*17)*(1-_Cue.w);
                    float z = sqrt(saturate(1-dot(q,q)));
                    float turn = _Flow.x*2.3 + node.w;
                    float angle = atan2(q.y, q.x+.00001);
                    float filament = sin(16*q.y + 3*z + 1.2*sin(angle*2+turn) - q.x*6);
                    float rim = exp(-abs(d-.995)*26);
                    float bands = pow(saturate(.5+.5*filament),4);
                    float sweep = smoothstep(.38,.88,_Flow.y + j*.04);
                    float strength = (.17 + .83*_Cue.z) * (1-.61*sweep);
                    c += float3(1,.64,.14) * strength * (rim*.89 + z*(.18 + bands*1.14) + exp(-d*d*.76)*.38);
                    float ripple = exp(-abs(d-1.07-1.9*max(phase,0))*31);
                    c += float3(1,.86,.52)*current*(.48*ripple+.30*bands*z+.23*rim);
                    c += flare(q*.39, (.09+.55*_Cue.z)*(.9+.31*current));
                }
                return c;
            }

            // Inverse projection of the tilted particle disk. Use the same pitch,
            // winding and camera as the names so the amber lanes sit under the arms.
            float3 galaxyDisc(float2 px, float scale, float arc)
            {
                float slope = (px.y-92-.092*px.x)/1525;
                float depth = (.64-.092*scale+10.6*slope)/max(.08,.338-.48*slope);
                float2 disk = float2(px.x*(10.6+.48*depth)/1525,depth);
                float u = length(disk)/(5.63*max(.12,scale));
                float a = atan2(disk.y,disk.x+.0001);
                float lane = 4*(a-arc+u*5.75);
                float crest = .5+.5*cos(lane);
                float cloud = .5+.5*sin(14*u + 2*a + .74*arc + sin(lane));
                float grain = .5+.5*cos(lane*3.0-.85*cloud);
                float falloff = (1-smoothstep(.58,1.12,u))*(.84-.22*sin(a));
                float3 fog = float3(1,.47,.094)*(.046+.45*crest*crest)*(.44+.68*cloud);
                float3 threads = float3(1,.81,.43)*pow(crest,6)*(.21+.34*grain);
                return falloff*(fog+threads) + float3(1,.72,.3)*exp(-u*u*24)*(.5+.46*crest);
            }

            float3 vortexLight(float2 p, float spin, float compression, float strength)
            {
                float stretch = max(.13,_StagePose.z);
                float y = (p.y*2.43/stretch + 2.12)/3.58;
                float x = p.x*2.43/stretch-sin(5.3*y+spin*.37)*(.94-.81*y);
                float lip = 6.2*y*(.35+.65*y);
                float flank = abs(x)/max(lip,.16);
                float axis = atan2(p.y*.8,p.x+.0001);
                float height = smoothstep(-.03,.19,y)*(1-smoothstep(.88,1.32,y));
                float3 c = float3(1,.49,.082)*height*strength*(.46*exp(-abs(x)*.96)+.31*exp(-abs(1-flank)*4.4));
                float2 k = p*float2(.58,2.61);
                float band = .5+.5*cos(3*atan2(k.y,k.x+.00001)-3*spin+length(k)*15);
                c += float3(1,.60,.15)*strength*exp(-length(k)*1.37)*(.11+.47*pow(band,5));
                // One narrowing iris followed by a small steady cross of light.
                float pinch = smoothstep(.21,.85,compression);
                float envelope = 1-smoothstep(0,.2,_Flow.y);
                float iris = length(p*float2(.75,1.54));
                float edge = exp(-abs(iris-.16-1.54*(1-pinch))*52);
                c += float3(1,.76,.28)*edge*pinch*(1-compression)*(.68+.24*sin(6*axis-2*spin));
                float beacon = exp(-abs(p.x)*83-abs(p.y)*3.1);
                float horizontal = exp(-abs(p.y)*239-abs(p.x)*2.6);
                c += float3(1,.84,.52)*pinch*envelope*(beacon*.4+horizontal*.85);
                return c;
            }

            float4 stage(float4 src, float2 uv)
            {
                float2 px = uv*float2(1920,1080)-float2(960,448-_StagePose.y);
                float2 p = px/350;
                float r = length(p);
                float angle = atan2(p.y,p.x+.00001);
                float charge = _Cue.z, focus = _Cue.w;
                float arc = _Flow.x, t = _Flow.y, g = _Flow.w;
                float3 light = 0;
                float shade = 0;
                bool finale = _Cue.x > 3.5;
                if(abs(_Cue.x-3)<.4)
                    light = cores(px)*g*g;
                else
                {
                    float gather = g*(.11 + .55*charge);
                    if(abs(_Cue.x-2)<.4)
                    {
                        light += galaxyDisc(px,_StagePose.z,arc) * (1-focus) * gather;
                        light += float3(1,.86,.47)*gather*(1-focus)*exp(-abs(p.x)*2.4-abs(p.y-.092*p.x)*52);
                    }
                    if(finale)
                    {
                        float suspension = smoothstep(.64,1,focus);
                        shade = (.09*g + charge*.12 + .54*suspension) * (1-smoothstep(0,.23,t));
                        light += vortexLight(p,arc,focus,gather*(1-focus));
                        gather *= 1-.92*suspension;
                    }
                    float surge = 1 + .075*sin(_Flow.z*5);
                    float hold = 1 - smoothstep(.01,.48,t);
                    light += flare(p*(1+focus*(finale ? 3.1 : .6)), (gather*surge+focus*.48)*hold);
                    if(t>=0)
                    {
                        float expand = 1-pow(1-saturate(t),3);
                        float w = (finale ? 3.53 : 2.95)*expand;
                        float oval = length(float2(p.x,p.y*1.74-.15*p.x));
                        float shock = abs(_Cue.x-2)<.4 ? oval : r;
                        float halo = exp(-abs(shock-w)*55)*1.16 + exp(-abs(shock-w)*11)*.46;
                        float sub = exp(-abs(r-w*.66)*67);
                        float shower = pow(saturate(.5+.5*cos(29*angle+3*sin(8*angle)+.54*t)),12);
                        float ray = pow(saturate(.5+.5*cos(16*angle+2*sin(angle*5)-.28*t)),4);
                        float fade = (1-smoothstep(.15,.98,t))*smoothstep(0,.065,t);
                        float beam = (.17 + ray*.42 + shower*.87) * exp(-r*(finale ? 1.06 : 1.83));
                        light += float3(1,.75,.28)*fade*(halo+sub*.8+beam*(finale ? 2.5 : 1.23));
                        if (finale)
                        {
                            float echo = saturate((t-.19)*1.55);
                            float front = 3.21*(1-(1-echo)*(1-echo));
                            float flash = smoothstep(0,.21,echo)*(1-smoothstep(.54,1,echo));
                            float braid = .5+.5*sin(10*angle+.6*sin(27*angle)-t*4);
                            light += flash*float3(1,.9,.51)*(.34+.6*braid)*
                                (exp(-abs(oval-front)*42)+.68*exp(-abs(oval-front+.095)*71));
                            float fans = .5+.5*cos(24*angle+.82*sin(angle*13)+r*.94+t*.9);
                            light += float3(1,.51,.11)*flash*pow(fans,7)*exp(-.6*r)*.8;
                        }
                        light += flare(p*(finale ? .68 : .83), .22 + fade*1.34);
                    }
                }
                src.rgb += light;
                src.a = max(src.a,saturate(light.r*.53));
                // Preserve the heading without cutting a horizontal seam through the curtain.
                float center = 1-smoothstep(.064,.32,abs(uv.x-.5));
                src *= 1 - _Cue.y*center*smoothstep(.665,.772,uv.y);
                src.a += (1-src.a)*shade;
                return src;
            }
            float4 frag(Output i) : SV_Target
            {
                float2 uv = i.uv;
                if (_Cue.x>.5 && _Cue.x<1.5)
                {
                    const float2 pivot = float2(.5,448.0/1080.0);
                    uv = pivot + (uv-pivot+float2(0,_StagePose.y/1080.0))/_StagePose.x;
                }
                float4 color = tex2D(_MainTex, uv);
                if (_EnergyBloom > .001)
                {
                    float2 d = _MainTex_TexelSize.xy * (10 + 12 * _EnergyBloom);
                    float3 glow = Bright(uv + float2(d.x,0)) + Bright(uv - float2(d.x,0))
                                 + Bright(uv + float2(0,d.y)) + Bright(uv - float2(0,d.y));
                    glow += .53 * (Bright(uv + d*1.5) + Bright(uv - d*1.5)
                        + Bright(uv + float2(d.x,-d.y)*1.5) + Bright(uv + float2(-d.x,d.y)*1.5));
                    glow *= .105 * _EnergyBloom;
                    color.rgb += glow;
                    color.a = max(color.a, saturate(max(glow.r, max(glow.g, glow.b))) * .59);
                    float edge = min(min(i.uv.x, 1-i.uv.x), min(i.uv.y, 1-i.uv.y));
                    color *= lerp(1, smoothstep(0, .067, edge), saturate(_EnergyBloom*3));
                }
                if (_Cue.x > .5) color = stage(color, i.uv);
                float peak = max(color.r, max(color.g,color.b));
                color.rgb /= 1 + max(0,peak-1) * .85;
                if (_Cue.x>.5)
                    color.gb += float2(.088,.135)*smoothstep(1.02,3,peak);
                return color * float4(i.color.rgb * i.color.a, i.color.a);
            }
            ENDCG
        }
    }
}
