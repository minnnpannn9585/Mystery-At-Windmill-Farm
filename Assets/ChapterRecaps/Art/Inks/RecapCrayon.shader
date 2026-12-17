Shader "Windmill/Recaps/Crayon"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Amount ("Ink coverage", Range(0, 1)) = 0.92
        _Grain ("Crayon grain", Range(0, 1.4)) = 0.8
        _Source0 ("Source 1 (A = range)", Color) = (0,0,0,0)
        _Ink0 ("Ink 1", Color) = (0,0,0,1)
        _Source1 ("Source 2 (A = range)", Color) = (0,0,0,0)
        _Ink1 ("Ink 2", Color) = (0,0,0,1)
        _Source2 ("Source 3 (A = range)", Color) = (0,0,0,0)
        _Ink2 ("Ink 3", Color) = (0,0,0,1)
        _Source3 ("Source 4 (A = range)", Color) = (0,0,0,0)
        _Ink3 ("Ink 4", Color) = (0,0,0,1)
        _Source4 ("Source 5 (A = range)", Color) = (0,0,0,0)
        _Ink4 ("Ink 5", Color) = (0,0,0,1)
        _Source5 ("Source 6 (A = range)", Color) = (0,0,0,0)
        _Ink5 ("Ink 6", Color) = (0,0,0,1)
        _Source6 ("Source 7 (A = range)", Color) = (0,0,0,0)
        _Ink6 ("Ink 7", Color) = (0,0,0,1)
        _Source7 ("Source 8 (A = range)", Color) = (0,0,0,0)
        _Ink7 ("Ink 8", Color) = (0,0,0,1)

        [HideInInspector] _StencilComp ("Stencil comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil", Float) = 0
        [HideInInspector] _StencilOp ("Stencil op", Float) = 0
        [HideInInspector] _StencilWriteMask ("Write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Read mask", Float) = 255
        [HideInInspector] _ColorMask ("Channels", Float) = 15
        [HideInInspector] [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Cut paper"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;
            half4 _TextureSampleAdd;
            half _Amount, _Grain;
            half4 _Source0, _Source1, _Source2, _Source3, _Source4, _Source5, _Source6, _Source7;
            half4 _Ink0, _Ink1, _Ink2, _Ink3, _Ink4, _Ink5, _Ink6, _Ink7;

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                if (_UIVertexColorAlwaysGammaSpace) o.color.rgb = UIGammaToLinear(o.color.rgb);
                #endif
                #ifdef UNITY_UI_CLIP_RECT
                float2 px = o.position.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 bounds = clamp(_ClipRect, -2e10, 2e10);
                o.mask.xy = v.vertex.xy * 2 - bounds.xy - bounds.zw;
                o.mask.zw = rcp(float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + 4 * abs(px));
                #else
                o.mask = 0;
                #endif
                return o;
            }

            // Work in an approximately perceptual space so a range also makes sense on dark inks.
            half3 paper(half3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return sqrt(max(0, c));
                #endif
            }

            half3 displayInk(half3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return c*c;
                #endif
            }

            // Overlapping colour ranges can be printed with the same ink.
            // Outside the chosen ranges (e.g. eyes, symbols) the source passes through.
            void mixInk(half3 c, half4 source, half3 pigment, inout half4 total)
            {
                half3 d = c - paper(source.rgb);
                const half3 channel = half3(.34, .42, .24);
                half tone = dot(d, channel);
                half3 chroma = d - tone;
                half dist = tone*tone + 2.4h*dot(chroma*chroma, channel);
                half reach = source.a * source.a;
                half w = saturate((reach - dist) / max(reach, .0001h));
                total += half4(paper(pigment), 1) * (w*w*w);
            }

            half3 relief(half3 c, float2 uv)
            {
                half4 neighbour = tex2D(_MainTex, uv);
                half3 delta = c - paper(neighbour.rgb);
                half fine = saturate(1.4h - dot(delta,delta) * 16);
                return delta * (fine * neighbour.a);
            }

            half3 printCrayon(half3 rgb, float2 uv)
            {
                // Match broad fields before restoring the high-frequency value of the original crayon.
                half3 original = paper(rgb);
                float2 dx = _MainTex_TexelSize.xy * 2.4;
                float2 dy = float2(dx.x, -dx.y);
                half3 detail = (relief(original, uv + dx) + relief(original, uv - dx)
                              + relief(original, uv + dy) + relief(original, uv - dy)) * .19h;
                half3 c = original - detail;
                half4 total = 0;
                mixInk(c, _Source0, _Ink0.rgb, total);
                mixInk(c, _Source1, _Ink1.rgb, total);
                mixInk(c, _Source2, _Ink2.rgb, total);
                mixInk(c, _Source3, _Ink3.rgb, total);
                mixInk(c, _Source4, _Ink4.rgb, total);
                mixInk(c, _Source5, _Ink5.rgb, total);
                mixInk(c, _Source6, _Ink6.rgb, total);
                mixInk(c, _Source7, _Ink7.rgb, total);
                half3 fibre = lerp(dot(detail, half3(.30,.56,.14)).xxx, detail, .23h);
                half coverage = smoothstep(.001h, .25h, total.w) * _Amount;
                half3 ink = total.rgb / max(total.w, .001h);
                return displayInk(saturate(lerp(original, ink + fibre * _Grain, coverage)));
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 sheet = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                half4 result = half4(printCrayon(sheet.rgb, i.uv), sheet.a) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                half2 cover = saturate((_ClipRect.zw - _ClipRect.xy - abs(i.mask.xy)) * i.mask.zw);
                result.a *= cover.x * cover.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - .001h);
                #endif
                result.rgb *= result.a;
                return result;
            }
            ENDCG
        }
    }
    Fallback "UI/Default"
    CustomEditor "EggRescue.Recaps.RecapCrayonEditor"
}
