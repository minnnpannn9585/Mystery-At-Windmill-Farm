Shader "EggRescue/UI/MagnifierGlass"
{
    Properties
    {
        _MainTex ("Background (same sprite as BodyBackdrop)", 2D) = "white" {}
        _Color ("Tint (UI Color)", Color) = (1,1,1,1)
        _LensCenter ("Lens Center UV", Vector) = (0.5,0.5,0,0)
        _LensSize ("Lens Size UV", Vector) = (0.18,0.18,0,0)
        _Zoom ("Zoom", Float) = 2.4
        _GlassTint ("Glass Tint", Color) = (0.86,0.94,1,0.12)
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _OutlineColor ("Outline Color", Color) = (0.10,0.30,0.40,1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _LensCenter;
            float4 _LensSize;
            float _Zoom;
            float4 _GlassTint;
            float4 _RimColor;
            float4 _OutlineColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 圆形镜片：uv 以镜片矩形自身为 0..1，半径 0.5；圆外直接丢弃，
                // 于是下面的放大镜 PNG 只露出外框与手柄，圆内换成实时放大的背景图。
                float2 p = i.uv - float2(0.5, 0.5);
                float r = length(p) * 2.0;
                if (r > 1.0) discard;

                // 把镜片内每一点反算回「背景图」的 UV：镜心对准镜心，倍率 2.4。
                // _LensSize 是镜片直径占整张背景图的比例，保证放大区随背景图尺寸自适应。
                float2 srcUV = _LensCenter.xy + p * _LensSize.xy / max(0.01, _Zoom);
                srcUV = saturate(srcUV);
                fixed4 c = tex2D(_MainTex, srcUV);

                // 冷色玻璃：轻微 tint，不做真折射，避免把纸面插画扭坏。
                c.rgb = lerp(c.rgb, c.rgb * _GlassTint.rgb, _GlassTint.a);

                // 左上高光：一条斜向软带，玻璃厚度读感的来源之一。
                float highlight = smoothstep(0.16, 0.0, abs(p.y + p.x * 0.45 - 0.18));
                highlight *= smoothstep(1.0, 0.45, r);
                c.rgb += highlight * 0.24;

                // 内白圈 + 外描边（规格 §6.2：白圈 8px / 深蓝描边 4px，这里按半径比例近似）。
                float whiteRing = smoothstep(0.78, 0.86, r) * (1.0 - smoothstep(0.90, 0.96, r));
                float outline = smoothstep(0.94, 0.985, r);
                c.rgb = lerp(c.rgb, _RimColor.rgb, whiteRing * 0.85);
                c.rgb = lerp(c.rgb, _OutlineColor.rgb, outline);
                c.a = i.color.a * _Color.a;
                return c;
            }
            ENDCG
        }
    }
}
