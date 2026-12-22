// Rocks, trees and bushes: the packs' flat gradient palettes get real surface detail from a world-space triplanar
// stone/bark photo texture (colour + normal), leaf cards are dried out and get cheap back-light.
// _LeafAtlas 1: pack atlas layout, bark strips live in uv x > 0.74, y < 0.51; everything else is a leaf card.
Shader "Kuldhara/Nature"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette / leaf atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _DetailMap ("Triplanar detail", 2D) = "gray" {}
        [Normal] _DetailNormal ("Triplanar normal", 2D) = "bump" {}
        _DetailTiling ("Tiles per metre", Float) = 0.5
        _DetailStrength ("Detail colour", Range(0, 1)) = 0.85
        _NormalStrength ("Detail normal", Range(0, 2)) = 1
        _LeafTint ("Dry leaf tint", Color) = (0.36, 0.33, 0.22, 1)
        _LeafDryness ("Leaf dryness", Range(0, 1)) = 0.8
        [Toggle] _LeafAtlas ("Uses leaf atlas", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.45
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
        TEXTURE2D(_DetailNormal);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _LeafTint;
            float _DetailTiling;
            half _DetailStrength, _NormalStrength, _LeafDryness, _LeafAtlas, _Cutoff, _Smoothness, _Cull;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        half IsLeaf(float2 uv) { return _LeafAtlas * (1 - step(0.74, uv.x) * step(uv.y, 0.51)); }

        // Eats ragged holes into the cards, so big smooth leaves read as dead, torn foliage. Returns the noise for colour mottling.
        half ClipLeaf(float2 uv, half alpha)
        {
            half noise = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv * 5).g;
            clip(lerp(1, alpha - _Cutoff - saturate(0.055 - noise) * 9, IsLeaf(uv)));
            return noise;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 fogAndVertexLight : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogAndVertexLight = half4(VertexLighting(o.positionWS, o.normalWS), ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(i.positionCS);
                #endif
                half4 palette = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half mottle = ClipLeaf(i.uv, palette.a);
                half leaf = IsLeaf(i.uv);
                half3 n = normalize(i.normalWS) * (front ? 1 : -1);

                // Triplanar stone / bark. Sampled for leaves too: a branch around it would break derivatives.
                float3 p = i.positionWS * _DetailTiling;
                half3 w = pow(abs(n), 4); w /= w.x + w.y + w.z;
                half3 detail = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.zy).rgb * w.x
                             + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xz).rgb * w.y
                             + SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, p.xy).rgb * w.z;
                half3 tx = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, p.zy), _NormalStrength);
                half3 ty = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, p.xz), _NormalStrength);
                half3 tz = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, p.xy), _NormalStrength);
                half3 nDetail = normalize(half3(0, tx.y, tx.x) * w.x + half3(ty.x, 0, ty.y) * w.y + half3(tz.x, tz.y, 0) * w.z + n);

                half3 solid = lerp(palette.rgb, detail * (0.55 + 0.9 * Luminance(palette.rgb)), _DetailStrength) * _BaseColor.rgb;
                half3 dry = lerp(palette.rgb, Luminance(palette.rgb) * 1.5 * _LeafTint.rgb, _LeafDryness) * lerp(0.35, 1.25, saturate(mottle * 6));
                half3 albedo = lerp(solid, dry, leaf);
                n = normalize(lerp(nDetail, n, leaf));
                // Large soft patches so repeated rocks and bushes never look identical.
                half patch = 0.5 + 0.5 * sin(i.positionWS.x * 0.31 + sin(i.positionWS.z * 0.23) * 2);
                albedo *= lerp(0.78, 1.12, patch);

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = n;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.fogAndVertexLight.w;
                input.vertexLighting = i.fogAndVertexLight.xyz;
                input.bakedGI = SampleSH(n);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.smoothness = _Smoothness * (1 - leaf);
                s.normalTS = half3(0, 0, 1);
                s.occlusion = 1;
                s.alpha = 1;

                half4 c = UniversalFragmentPBR(input, s);
                Light sun = GetMainLight(input.shadowCoord);
                c.rgb += leaf * albedo * sun.color * sun.shadowAttenuation * saturate(-dot(n, sun.direction)) * 0.45; // moon through dry leaves
                c.rgb = MixFog(c.rgb, input.fogCoord);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - ws);
                #else
                float3 dir = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, dir)));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipLeaf(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                ClipLeaf(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
}
