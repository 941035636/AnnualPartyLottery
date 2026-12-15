Shader "AnnualPartyLottery/GalaGold"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Particle ("Soft particle", Float) = 0
        _DstBlend ("Destination blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha [_DstBlend], One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Particle;

            struct Input
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolated
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Interpolated vert(Input v)
            {
                Interpolated o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Interpolated i) : SV_Target
            {
                float2 centered = abs(i.uv * 2 - 1);
                if (_Particle > 2.5)
                {
                    float glaze = saturate(1 - centered.y) * (.22 + .78 * (1 - centered.x));
                    return fixed4(i.color.rgb, i.color.a * glaze);
                }
                if (_Particle > 1.5)
                {
                    float light = saturate(1 - centered.y);
                    return fixed4(i.color.rgb, i.color.a * light);
                }
                if (_Particle > 0.5)
                {
                    float glow = saturate(1 - dot(centered, centered));
                    return fixed4(i.color.rgb * _Color.rgb, i.color.a * _Color.a * glow * glow);
                }
                float edge = smoothstep(.90, .985, max(centered.x, centered.y));
                fixed3 face = _Color.rgb * lerp(.45, .85, i.uv.y);
                fixed3 color = lerp(face, fixed3(1, .82, .49), edge * .82);
                return fixed4(color, _Color.a * lerp(.74, 1, edge));
            }
            ENDCG
        }
    }
}
