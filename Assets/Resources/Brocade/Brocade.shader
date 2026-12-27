Shader "AnnualParty/Brocade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Silk", 2D) = "white" {}
        _Skein ("Sky / fibres / embroidery", 2D) = "black" {}
        _Chapter ("Chapter", Float) = 0
        _Release ("Seconds from launch", Float) = -1
        [Toggle(TABLET)] _Tablet ("Lacquer", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ TABLET
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                return o;
            }

            sampler2D _MainTex, _Skein;
            float _Chapter, _Release;
            static const half3 gold = half3(1,.65,.23);
            float bell(float v) { return exp2(-v*v); }

            // An initial ripple follows the two halves of the tablet. The returning
            // stroke passes through the valley under the lettering, not over the names.
            half3 shuttle(float2 p, float t)
            {
                float x = abs(p.x - 960);
                float u = saturate((x-185.)/775.);
                float v = p.y - 944. + u*(78.*u + 32.*sin(6.*u)) + 11.*sin(11.*u)*u;
                float sweep = smoothstep(.015,.68,t);
                float strand = bell(v/1.3) + .35*bell((v+3.+9.*u)/.94) + .2*bell(v/9.);
                float brush = bell((u-sweep)*7.) + .41*bell((u-sweep+.13)*5.);
                float forward = strand*brush*smoothstep(184.,225.,x);
                float k = x/960.;
                float arch = p.y - 680. - 205.*sin(1.72*k) - 32.*sin(6.28*k);
                float reverse = bell((k-1.+smoothstep(.40,1.48,t))*4.5) *
                    (.55*bell(arch/1.12)+.21*bell((arch+7.*sin(7.*k))/2.)+.085*bell(arch/16.));
                return gold*(forward + reverse*smoothstep(.43,.65,t))*
                    smoothstep(0.,.09,t)*(1.-smoothstep(1.06,1.54,t));
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                half4 c = tex2D(_MainTex, i.uv);
                #ifdef TABLET
                    float u = i.uv.x + .125*i.uv.y;
                    float gleam = bell((u - frac(t*.154)*1.92 + .39)*9.);
                    float edge = smoothstep(.3,.76,c.g);
                    c.rgb += gold*(gleam*(.045+.46*edge) + edge*.09*sin(t*1.6+u*7.));
                #else
                    float2 p = float2(i.uv.x,1.-i.uv.y)*float2(1920,1080);
                    float x = abs(p.x-960.);
                    if (p.y < 310.)
                    {
                        float glint = bell((x-590.+225.*sin(.52*t)+p.y*.27)/155.);
                        c.rgb += gold*glint*smoothstep(.065,.38,c.g)*.21;
                    }
                    // Mask only the lower 40% of the screen. R is occlusion by
                    // rock, G records individual threads, B is the concealed ram.
                    if (p.y > 648.)
                    {
                        float2 uv = i.uv*float2(1,2.5);
                        half3 map = tex2Dlod(_Skein,float4(uv,0,0)).rgb;
                        float slope = p.y+.00014*x*x;
                        float flow = .5+.5*sin(.012*p.x+.038*p.y-1.17*t);
                        float warp = sin(.008*p.x+.38*t)+.5*sin(.025*p.x-.56*t);
                        float bank = bell((slope-966.+warp*18.)/37.);
                        float life = .5+.5*sin(.013*p.x-.5*t+.012*p.y);
                        float ridge = map.g*(.08+.44*flow*flow+.23*life);
                        c.rgb += gold*ridge;
                        c.rgb += half3(.9,.48,.24)*map.r*(.036+.068*life)*bank;
                        c.rgb += gold*map.b*(.068+.32*bell((frac(t/14.)-.52)*10.));
                        float lift = smoothstep(648.,752.,p.y);
                        if (_Chapter > 2.5)
                        {
                            float2 d = (p-float2(960,929))/float2(398,154);
                            float sun = exp2(-dot(d,d)*1.96);
                            float rays = .5+.5*cos(atan2(d.y-.14,d.x)*54.+t*.13);
                            c.rgb += half3(.46,.143,.028)*map.r*lift*sun*(.83+.11*life+.09*rays*rays);
                        }
                        else if (_Chapter > 1.5)
                        {
                            float col = round((p.x-960.)/373.);
                            float2 d = float2(p.x-960.-373.*col,slope-949.)/float2(94,74);
                            float glow = bell((frac(t*.125-col*.16)-.5)*5.4);
                            c.rgb += gold*lift*(.08+.42*glow)*exp2(-dot(d,d))*map.r;
                        }
                        else if (_Chapter > .5)
                        {
                            float v = slope-914.-warp*15.;
                            float current = bell((v+23.*sin(.012*p.x-.74*t))/14.);
                            c.rgb += half3(.21,.50,.65)*(.18*current+.16*bank)*map.r;
                            c.rgb += gold*(.3*bell(v/1.05)+.13*bell(v/7.))*life*map.r;
                        }
                    }
                    if (_Release >= 0. && _Release < 1.54 && p.y > 580.)
                        c.rgb += shuttle(p,_Release);
                #endif
                return c*i.color;
            }
            ENDCG
        }
    }
}
