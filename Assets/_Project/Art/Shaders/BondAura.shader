// Spirit bond aura: an additive fresnel rim on a slightly inflated copy of the body,
// with bands drifting upward so it reads as living energy rather than an outline.
// _Intensity is driven by BondVisuals (shield level, bond break flare); 0 = invisible.
Shader "KingdomJam/BondAura"
{
    Properties
    {
        _Color ("Color", Color) = (0.31, 0.89, 0.82, 1)
        _Power ("Rim Power", Float) = 2.2
        _Intensity ("Intensity", Float) = 1
        _Inflate ("Inflate (m)", Float) = 0.012
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Aura"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Power;
                float _Intensity;
                float _Inflate;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // Inflate in world metres, so the import scale of the model doesn't matter.
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz) + o.normalWS * _Inflate;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float rim = pow(1.0 - saturate(dot(normalize(i.normalWS), view)), _Power);
                float flow = 0.6 + 0.4 * sin(i.positionWS.y * 9.0 - _Time.y * 4.0 + sin(i.positionWS.x * 5.0 + _Time.y) * 1.5);
                return half4(_Color.rgb * rim * flow * _Intensity, 1.0);
            }
            ENDHLSL
        }
    }
}
