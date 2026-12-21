Shader "FarmCraft/Loam"
{
    Properties
    {
        [MainTexture] _BaseMap("Packed earth", 2D) = "white" {}
        [Normal] _BumpMap("Chalk chips and grains", 2D) = "bump" {}
        _Lanes("Verge, wear, contact shade", 2D) = "white" {}
        _Grass("Grove turf", 2D) = "white" {}
        [MainColor] _BaseColor("Earth tint", Color) = (1, 1, 1, 1)
        _BumpScale("Relief", Range(0,2)) = 0.7
        [HideInInspector] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "Footpaths"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Lanes); SAMPLER(sampler_Lanes);
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _BumpScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.fog = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // UV0 covers the entire farm. The earth wash and grass share a continuous
                // projection across the joined sections of the drive.
                half3 lane = SAMPLE_TEXTURE2D(_Lanes, sampler_Lanes, i.uv).rgb;
                float2 metres = i.uv * 128 - float2(80,54);
                float2 st = metres / 10.75;
                half3 dust = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, st).rgb;
                half3 wash = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(st.x+st.y, st.y-st.x)*0.395).rgb;
                half3 turf = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, (metres + float2(146.3,119.5))/15).rgb;
                half2 chip = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, st), _BumpScale).xy;
                half edge = lane.r + (dust.g-0.32h) * 0.92h + (wash.r-0.51h) * 0.81h;
                half3 earth = lerp(dust, wash, 0.21h) * _BaseColor.rgb;
                earth *= 1.0h + (lane.g-0.5h)*half3(0.78h,0.91h,1.02h);
                half3 fringe = lerp(turf, earth*half3(0.85h,1.0h,0.68h), smoothstep(0.10h,0.71h,edge));
                half3 albedo = lerp(fringe,earth,smoothstep(0.4h,0.8h,edge));
                albedo *= 1.0h - half3(0.55h,0.61h,0.56h)*lane.b;

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadows = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    float4 shadows = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light sun = GetMainLight(shadows);
                half3 n = normalize(i.normalWS);
                half slope = dot(n,sun.direction);
                half relief = dot(chip,sun.direction.xz) * saturate(edge);
                half3 sunlit = lerp(half3(1.0h,1.0h,1.0h),sun.color,0.09h);
                sunlit *= lerp(0.57h,1.0h,smoothstep(-0.05h,0.68h,slope));
                sunlit *= 1.0h + 0.49h*relief;
                half3 lighting = lerp(half3(0.39h,0.46h,0.59h),sunlit,sun.shadowAttenuation);
                return half4(MixFog(albedo*lighting,i.fog),1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack Off
}
