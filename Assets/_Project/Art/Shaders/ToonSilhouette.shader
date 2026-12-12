Shader "KingdomJam/ToonSilhouette"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.07,0.05,0.04,1)
        _OutlineWidth ("Outline Width", Range(0,0.08)) = 0.02
        [IntRange] _StencilRef ("Stencil Ref", Range(1,255)) = 2
        _Dissolve ("Dissolve", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Silhouette"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            Stencil { Ref [_StencilRef] Comp NotEqual Pass Keep }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                half _StencilRef;
                half _Dissolve;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float dist = distance(positionWS, GetCameraPositionWS());
                positionWS += normalWS * _OutlineWidth * clamp(dist * 0.15, 0.6, 2.5);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(_Dissolve > 0.0 ? -1.0 : 1.0);
                return half4(MixFog(_OutlineColor.rgb, i.fog), 1.0);
            }
            ENDHLSL
        }
    }
}
