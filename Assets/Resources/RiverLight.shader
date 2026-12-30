Shader "AnnualParty/StarRiverLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Moving lake", 2D) = "black" {}
        _Journey ("Journey", 2D) = "black" {}
        _Rise ("Ridge light", Range(0,1)) = 0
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
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                return o;
            }
            sampler2D _MainTex;
            sampler2D _Journey;
            float4 _MainTex_TexelSize;
            float _Rise;
            float4 _Flow; // elapsed show time and remaining river strength
            half4 frag(v2f i):SV_Target
            {
                float2 uv = i.uv;
                half3 lake = tex2D(_MainTex,uv).rgb;
                // Reveal the inscription rules only as the stars land.
                float y = (1 - uv.y) * 1080;
                float rule = min(abs(y-443), abs(y-752));
                float mask = (1 - smoothstep(4,10,rule)) * (1 - smoothstep(.34,.93,abs(uv.x-.5)*2));
                float2 offset = float2(0,12.0/1080.0);
                half3 shore = (tex2D(_MainTex,uv+offset).rgb + tex2D(_MainTex,uv-offset).rgb) * .5;
                lake = lerp(lake,shore,mask*(1 - smoothstep(0,.25,_Rise)));
                float span = abs(2*uv.x-1);
                float a = i.tint.a;
                // The mist opens from the river mouth towards the edges.
                float cut = smoothstep(0,1, 1.6*a-.36*span-.24*abs(uv.y-.47)*1.85);
                // Retain the actual filmed gold and crimson strands. The travelling
                // shimmer changes their light, never their silhouette or centre line.
                if (_Flow.y > 0 && uv.y < .56)
                {
                    half3 shot = tex2D(_Journey,uv).rgb;
                    float water = smoothstep(.12,.54,shot.r-shot.b+.12) * smoothstep(.22,.76,shot.r);
                    water *= smoothstep(488,655,y) * (1 - smoothstep(914,1080,y));
                    float downstream = (uv.x*.68 - uv.y)*17 - _Flow.x*3.6;
                    float ripple = .5 + .5*sin(downstream + 2.2*shot.g);
                    float shimmer = .5 + .5*sin(2.7*downstream + shot.r*13);
                    float glints = ripple*ripple * shimmer;
                    half3 stream = shot * (.52 + .17*ripple + .3*glints);
                    stream += half3(.16,.116,.053)*glints;
                    lake = lerp(lake,stream,water * _Flow.y);
                }
                float seam = 4*cut*(1-cut);
                float horizon = exp2(-85*(uv.y-.51)*(uv.y-.51));
                lake += seam*horizon*half3(.135,.094,.042);
                float2 dy = float2(0,2.6*_MainTex_TexelSize.y);
                half edge = lake.r - .5*(tex2D(_MainTex,uv+dy).r + tex2D(_MainTex,uv-dy).r);
                float front = smoothstep(0,.32,1.34*_Rise-span);
                float mountain = smoothstep(.51,.59,uv.y);
                float rim = saturate(edge*4)*smoothstep(.07,.31,lake.r);
                lake += half3(1,.68,.26)*front*mountain*(.49*rim+.05*horizon);
                return half4(lake*i.tint.rgb,cut);
            }
            ENDCG
        }
    }
}
