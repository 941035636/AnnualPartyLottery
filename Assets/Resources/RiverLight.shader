Shader "AnnualParty/StarRiverLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Moving lake", 2D) = "black" {}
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
            float4 _MainTex_TexelSize;
            float _Rise;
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
                float seam = 4*cut*(1-cut);
                float horizon = exp2(-85*(uv.y-.51)*(uv.y-.51));
                lake += seam*horizon*half3(.26,.16,.056);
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
