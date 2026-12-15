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
            float4 _Cue, _Flow, _Nodes[5];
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
                    float z = sqrt(saturate(1-dot(q,q)));
                    float turn = _Flow.x*2.3 + node.w;
                    float angle = atan2(q.y, q.x+.00001);
                    float filament = sin(16*q.y + 3*z + 1.2*sin(angle*2+turn) - q.x*6);
                    float rim = exp(-abs(d-.995)*26);
                    float bands = pow(saturate(.5+.5*filament),4);
                    float sweep = smoothstep(.38,.88,_Flow.y + j*.04);
                    float strength = (.17 + .83*_Cue.z) * (1-.61*sweep);
                    c += float3(1,.64,.14) * strength * (rim*.89 + z*(.18 + bands*1.14) + exp(-d*d*.76)*.38);
                    c += flare(q*.39, (.09+.58*_Cue.z)*(.94+.06*sin(turn)));
                }
                return c;
            }

            float4 stage(float4 src, float2 uv)
            {
                float2 px = uv*float2(1920,1080)-float2(960,448);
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
                        float2 disk = float2(p.x,(p.y-.099*p.x-.035)*2.78);
                        float rho = length(disk);
                        float theta = atan2(disk.y,disk.x+.0001);
                        float arm = .5+.5*cos(4*(theta-arc + rho*2.74/max(.12,1-.85*focus)));
                        light += float3(1,.61,.17) * gather * (1-focus) * exp(-rho*.96)
                            * (.39+pow(arm,4)*1.31);
                    }
                    if(finale)
                    {
                        float suspension = smoothstep(.64,1,focus);
                        shade = (.13 * g + charge*.14 + .37*suspension) * (1-smoothstep(0,.18,t));
                        float a = length(p*float2(.64,2.84));
                        float spin = atan2(p.y*2.84,p.x*.64+.00001);
                        float band = .5+.5*cos(4*spin - 4*arc + a*17);
                        light += float3(1,.61,.115) * gather * (1-focus)
                            * (pow(band,5)*.62 + .16) * exp(-a*1.24);
                        gather *= 1-.91*suspension;
                    }
                    float surge = 1 + .075*sin(_Flow.z*5);
                    float hold = 1 - smoothstep(.01,.48,t);
                    light += flare(p*(1+focus*(finale ? 3.1 : .6)), (gather*surge+focus*.48)*hold);
                    if(t>=0)
                    {
                        float expand = 1-pow(1-saturate(t),3);
                        float w = (finale ? 3.34 : 2.55)*expand;
                        float halo = exp(-abs(r-w)*38)*1.4 + exp(-abs(r-w)*9)*.42;
                        float sub = exp(-abs(r-w*.66)*67);
                        float shower = pow(saturate(.5+.5*cos(29*angle+3*sin(8*angle)+.54*t)),12);
                        float ray = pow(saturate(.5+.5*cos(16*angle+2*sin(angle*5)-.28*t)),4);
                        float fade = (1-smoothstep(.15,.98,t))*smoothstep(0,.065,t);
                        float beam = (.17 + ray*.42 + shower*.87) * exp(-r*(finale ? 1.06 : 1.83));
                        light += float3(1,.75,.28)*fade*(halo+sub*.8+beam*(finale ? 2.85 : 1.4));
                        light += flare(p*(finale ? .62 : .83), .25 + fade*1.6);
                    }
                }
                src.rgb += light;
                src.a = max(src.a,saturate(light.r*.53));
                // Preserve the heading without cutting a horizontal seam through the curtain.
                float center = 1-smoothstep(.08,.4,abs(uv.x-.5));
                src *= 1 - _Cue.y*center*smoothstep(.68,.764,uv.y);
                src.a += (1-src.a)*shade;
                return src;
            }
            float4 frag(Output i) : SV_Target
            {
                float4 color = tex2D(_MainTex, i.uv);
                if (_EnergyBloom > .001)
                {
                    float2 d = _MainTex_TexelSize.xy * (10 + 12 * _EnergyBloom);
                    float3 glow = Bright(i.uv + float2(d.x,0)) + Bright(i.uv - float2(d.x,0))
                                 + Bright(i.uv + float2(0,d.y)) + Bright(i.uv - float2(0,d.y));
                    glow += .53 * (Bright(i.uv + d*1.5) + Bright(i.uv - d*1.5)
                        + Bright(i.uv + float2(d.x,-d.y)*1.5) + Bright(i.uv + float2(-d.x,d.y)*1.5));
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
