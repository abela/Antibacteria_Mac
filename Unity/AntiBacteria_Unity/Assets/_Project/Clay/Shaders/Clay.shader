// Clay: soft wrapped light, blue lamp rim, baked soft shadowing from vertex alpha, thumbprint bumps.
// Vertex colour rgb = sqrt(albedo), a = baked occlusion. UV0 = (glow, sheen).
Shader "AntiBacteria/Clay"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _RimColor ("Rim (lamp) colour", Color) = (0.55,0.72,1,1)
        _RimStrength ("Rim strength", Range(0,4)) = 1.2
        _Wrap ("Light wrap", Range(0,1)) = 0.38
        _Gloss ("Sheen", Range(0,3)) = 1
        _Bump ("Thumbprint bumps", Range(0,1)) = 0.3
        _BumpScale ("Bump scale", Float) = 9
        _Glow ("Glow strength", Float) = 4
        _Flash ("Hit flash", Range(0,1)) = 0
        _Faceted ("Faceted low-poly look", Range(0,1)) = 0
        _FloorGrid ("Floor grid", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _RimColor;
            half _RimStrength;
            half _Wrap;
            half _Gloss;
            half _Bump;
            half _BumpScale;
            half _Glow;
            half _Flash;
            half _Faceted;
            half _FloorGrid;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : COLOR; float2 uv : TEXCOORD2; float3 positionOS : TEXCOORD3; };

            float hash3(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
            float vnoise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash3(i), hash3(i + float3(1,0,0)), f.x), lerp(hash3(i + float3(0,1,0)), hash3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0,0,1)), hash3(i + float3(1,0,1)), f.x), lerp(hash3(i + float3(0,1,1)), hash3(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS; OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color; OUT.uv = IN.uv; OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float3 N = normalize(IN.normalWS);
                if (_Faceted > 0.5) { N = normalize(cross(ddy(IN.positionWS), ddx(IN.positionWS))); if (dot(N, V) < 0.0) N = -N; }
                half3 alb = IN.color.rgb * IN.color.rgb * _Tint.rgb;
                half occ = IN.color.a;
                half glow = IN.uv.x;
                half spec = IN.uv.y * 2.0 * _Gloss;

                if (_FloorGrid > 0.5)
                {
                    // the slide grid, pressed into the clay by hand: wobbly lines every 4 units
                    float2 g2 = IN.positionWS.xz + 0.12 * (float2(vnoise(float3(IN.positionWS.xz * 0.6, 2.0)), vnoise(float3(IN.positionWS.xz * 0.6, 8.0))) - 0.5);
                    float2 fr = frac(g2 / 4.0 + 0.5) - 0.5;
                    float2 gd = abs(fr) * 4.0; float gl = min(gd.x, gd.y);
                    alb *= lerp(0.88, 1.12, hash3(float3(floor(g2 / 4.0 + 0.5), 1.0)));
                    alb *= lerp(0.5, 1.0, smoothstep(0.02, 0.2, gl));
                    alb = lerp(alb, alb * 1.3, smoothstep(0.55, 0.8, vnoise(float3(IN.positionWS.xz * 0.5, 3.0))) * 0.5);
                    float2 dg = gd.x < gd.y ? float2(sign(fr.x), 0.0) : float2(0.0, sign(fr.y));
                    N = normalize(N + float3(dg.x, 0.0, dg.y) * 0.55 * smoothstep(0.24, 0.05, gl));
                }
                float3 po = IN.positionOS * _BumpScale;
                N = normalize(N + _Bump * 0.3 * (float3(vnoise(po), vnoise(po + 5.3), vnoise(po + 9.1)) - 0.5));

                Light L = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half sh = L.shadowAttenuation;
                half d1 = saturate((dot(N, L.direction) + _Wrap) / (1.0 + _Wrap));
                half3 col = alb * (SampleSH(N) * occ + L.color * d1 * lerp(0.3, 1.0, sh) * lerp(0.6, 1.0, occ));
                // light bleeding round the terminator: the gummy, soft look
                col += 0.15 * alb * alb * L.color * smoothstep(-0.75, 0.1, dot(N, L.direction)) * (1.0 - d1) * occ;
            #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light l = GetAdditionalLight(li, IN.positionWS);
                    half dl = saturate((dot(N, l.direction) + 0.3) / 1.3);
                    col += alb * l.color * (l.distanceAttenuation * dl) * lerp(0.6, 1.0, occ);
                    col += l.color * (l.distanceAttenuation * spec * 0.4 * pow(saturate(dot(N, normalize(l.direction + V))), 30.0));
                }
            #endif
                half ndv = saturate(dot(N, V));
                float3 rimDir = normalize(mul((float3x3)UNITY_MATRIX_I_V, float3(0.55, 0.6, -0.58)));
                col += lerp(alb, half3(1,1,1), 0.5) * _RimColor.rgb * (_RimStrength * pow(1.0 - ndv, 3.0) * smoothstep(-0.25, 0.5, dot(N, rimDir)) * occ);
                half nh = saturate(dot(N, normalize(L.direction + V)));
                col += L.color * (spec * (pow(nh, 45.0) + 0.8 * pow(nh, 400.0)) * sh * occ);
                col += alb * glow * _Glow;
                col = lerp(col, half3(1.15, 1.15, 1.15), _Flash * 0.85);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vertS
            #pragma fragment fragS
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct AttributesS { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vertS(AttributesS IN) : SV_POSITION
            {
                float3 pw = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - pw);
            #else
                float3 ld = _LightDirection;
            #endif
                float4 pc = TransformWorldToHClip(ApplyShadowBias(pw, nw, ld));
            #if UNITY_REVERSED_Z
                pc.z = min(pc.z, UNITY_NEAR_CLIP_VALUE);
            #else
                pc.z = max(pc.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return pc;
            }
            half4 fragS() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vertD
            #pragma fragment fragD
            float4 vertD(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 fragD() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
