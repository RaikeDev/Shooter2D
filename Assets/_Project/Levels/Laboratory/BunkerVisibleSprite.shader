Shader "Shooter2D/Bunker Visible Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _UseCover ("Show Occlusion", Float) = 0
        [PerRendererData] _UseDoorMask ("Show Door Occlusion", Float) = 0
        [PerRendererData] _DoorMask ("Door Sprite Texture", 2D) = "black" {}
        [PerRendererData] _DoorMaskU ("Door U Projection", Vector) = (0, 0, 0, 0)
        [PerRendererData] _DoorMaskV ("Door V Projection", Vector) = (0, 0, 0, 0)
        [PerRendererData] _DoorMaskRect ("Door UV Bounds", Vector) = (0, 0, 1, 1)
        _SpriteUvBounds ("Sprite UV Bounds", Vector) = (0, 0, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _DepthTest ("Depth Test", Float) = 8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay+10" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [_DepthTest]

        Pass
        {
            Name "Bunker Sprite"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DoorMask);
            SAMPLER(sampler_DoorMask);

            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _UseCover;
                float _UseDoorMask;
                float4 _DoorMaskU;
                float4 _DoorMaskV;
                float4 _DoorMaskRect;
                float4 _SpriteUvBounds;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            bool IsBehindDoor(float3 positionWS)
            {
                if (_UseDoorMask < 0.5)
                    return false;
                float4 worldPosition = float4(positionWS, 1);
                float2 uv = float2(dot(_DoorMaskU, worldPosition), dot(_DoorMaskV, worldPosition));
                return all(uv >= _DoorMaskRect.xy) && all(uv <= _DoorMaskRect.zw)
                    && SAMPLE_TEXTURE2D(_DoorMask, sampler_DoorMask, uv).a > 0.5;
            }

            bool IsBehindScenery(float4 positionCS)
            {
                if (_UseCover < 0.5)
                    return false;
                float scenery = SampleSceneDepth(GetNormalizedScreenSpaceUV(positionCS));
                #if UNITY_REVERSED_Z
                    return scenery > positionCS.z + 0.00004;
                #else
                    return scenery < positionCS.z - 0.00004;
                #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(min(input.uv - _SpriteUvBounds.xy, _SpriteUvBounds.zw - input.uv));
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                if (sprite.a <= 0)
                    return sprite;

                bool scenery = IsBehindScenery(input.positionCS);
                if (scenery && _UseCover > 1.5)
                    return half4(0, 0, 0, 0);
                if (!scenery && !IsBehindDoor(input.positionWS))
                    return sprite;

                float2 pixel = _MainTex_TexelSize.xy;
                half neighbor = min(
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(pixel.x, 0)).a,
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(pixel.x, 0)).a);
                neighbor = min(neighbor, min(
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, pixel.y)).a,
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - float2(0, pixel.y)).a));
                half edge = saturate(sprite.a - neighbor);
                sprite.rgb = lerp(sprite.rgb, half3(.44, .61, .57), edge);
                sprite.a *= lerp(.10, .56, edge);
                return sprite;
            }
            ENDHLSL
        }
    }
}
