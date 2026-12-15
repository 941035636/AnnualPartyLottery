Shader "AnnualPartyLottery/EnergyOrb"
{
    Properties
    {
        _Charge ("Charge", Float) = 0
        _Orb ("Orb opacity", Float) = 0
        _Heat ("HDR intensity", Float) = 0
        _Pulse ("Pulse", Float) = 0
        _Shock ("Shock progress", Float) = -1
        _Contraction ("Core radius", Float) = 1
        _SpinAxis ("Shared spin axis", Vector) = (0,1,0,0)
        _Surge ("Storm surge", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Charge, _Orb, _Heat, _Pulse, _Shock, _Contraction;
            float3 _SpinAxis;
            float _Surge;
            float4x4 _InversePose;
            struct V { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct P { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            P vert(V v) { P o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }

            float4 frag(P i) : SV_Target
            {
                float2 p = (i.uv * 2 - 1) * 1.54;
                float r = length(p);
                float radius = max(.15, _Contraction * .94);
                float2 s = p / radius;
                float sr = length(s);
                float t = _Time.y;
                float z = sqrt(saturate(1 - dot(s,s)));
                // The camera looks along +Z, so the visible sphere surface is at -Z.
                float3 q = mul((float3x3)_InversePose, float3(s, -z));
                float latitude = dot(q, _SpinAxis);
                float3 reference = abs(_SpinAxis.z) < .92 ? float3(0,0,1) : float3(1,0,0);
                float3 tangent = normalize(cross(_SpinAxis, reference));
                float azimuth = atan2(dot(q, cross(tangent, _SpinAxis)), dot(q, tangent));
                float jitter = .084 * sin(azimuth * 4 + latitude * 9 + .33 * sin(t * 1.17));
                float filaments = pow(saturate(.5+.5*sin(latitude * 37 + jitter + sin(azimuth * 2 + latitude * 4)*.28)), 12);
                float streak = pow(saturate(.54+.46*sin(azimuth * 2 + latitude * 13)), 4);
                float lanes = pow(saturate(.48 + .52 * sin(latitude * 15 + .22*sin(azimuth))), 5);
                float equator = exp(-abs(latitude + .019*sin(2*azimuth)) * 13);
                float seam = pow(saturate(.52 + .48*sin(azimuth*3+latitude*8)), 7) * equator;
                float inside = 1 - smoothstep(.975, 1.015, sr);
                float rim = pow(saturate(1-z), 3.2) * inside;
                float angle = atan2(p.y, p.x);
                float corona = exp(-abs(sr-1) * 16) * (.18+.48*streak+.28*equator) * _Orb;
                float halo = exp(-r*r*(7 - _Charge * 2)) * (.12+_Pulse*.07) * _Orb;
                float core = exp(-sr*sr*11) * (.12+_Pulse*.20) * _Orb;
                float shock = 0, crest = 0, platinum = 0;
                if (_Shock >= 0)
                {
                    float wave = lerp(.16,1.42,sqrt(saturate(_Shock)));
                    float tail = 1-smoothstep(.18,1,_Shock);
                    float ripple = abs(r - wave + .009*sin(12*angle+_Shock*5));
                    shock = exp(-ripple * 23)*tail*(.82+.18*sin(9*angle+_Shock*4));
                    crest = (exp(-ripple*115) + .29*exp(-abs(r-wave+.057)*80))*tail;
                    platinum = exp(-r*r*39)*(1-smoothstep(.02,.32,_Shock));
                }
                float3 copper = float3(.53,.30,.071);
                float3 gold = float3(1,.82,.36);
                float3 white = float3(1,.97,.84);
                float surface = inside * _Orb;
                float body = surface*(.13 + .1*z + .13*lanes);
                float current = surface*(filaments*(.10+.33*streak)+equator*.25+seam*.24);
                float bright = core + surface*rim*.24 + surface*seam*(.12+_Surge*.16);
                float3 light = (copper*body + gold*(halo + corona*.62 + current) + white*bright)*(1 + _Heat*.43);
                light += gold * shock * .92 + white * (crest*.90 + platinum*1.4);
                float alpha = saturate(body*.62 + current*.61 + halo + corona*.22 + shock*.46 + crest*.27);
                return float4(light, alpha);
            }
            ENDCG
        }
    }
}
