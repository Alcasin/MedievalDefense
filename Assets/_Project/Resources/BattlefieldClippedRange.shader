Shader "MedievalDefense/BattlefieldClippedRange"
{
    Properties
    {
        _ClipRect ("Battlefield Bounds", Vector) = (-2.55, -3.35, 2.55, 3.65)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Output
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
                half4 color : COLOR;
            };

            float4 _ClipRect;

            Output Vert(Input input)
            {
                Output output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world.xy;
                output.color = input.color;
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                clip(input.positionWS.x - _ClipRect.x);
                clip(_ClipRect.z - input.positionWS.x);
                clip(input.positionWS.y - _ClipRect.y);
                clip(_ClipRect.w - input.positionWS.y);
                return input.color;
            }
            ENDHLSL
        }
    }
}
