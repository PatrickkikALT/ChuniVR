Shader "ChuniVR/Side Partition LEDs" {
  Properties {
    [NoScaleOffset] _LedMap ("LED Colors", 2D) = "black" {}
    _HeightRange ("Strip Bottom (X) Top (Y), Object Space", Vector) = (0, 1, 0, 0)
    _Intensity ("Intensity", Range(0, 8)) = 1
  }

  SubShader {
    Tags {
      "RenderType" = "Opaque"
      "Queue" = "Geometry+1"
      "RenderPipeline" = "UniversalPipeline"
    }

    Pass {
      Name "Unlit"
      Blend One OneMinusSrcAlpha
      ZWrite Off

      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #pragma multi_compile_instancing

      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

      TEXTURE2D(_LedMap);
      SAMPLER(sampler_LedMap);

      CBUFFER_START(UnityPerMaterial)
        float4 _HeightRange;
        half _Intensity;
      CBUFFER_END

      struct Attributes {
        float4 positionOS : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
      };

      struct Varyings {
        float4 positionCS : SV_POSITION;
        float2 strip : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
      };

      Varyings Vert(Attributes input) {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = GetVertexPositionInputs(input.positionOS.xyz).positionCS;
        output.strip.x = input.positionOS.x;
        output.strip.y = (input.positionOS.z - _HeightRange.x) / (_HeightRange.y - _HeightRange.x);
        return output;
      }

      half4 Frag(Varyings input) : SV_Target {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = float2(input.strip.x > 0 ? 0.25 : 0.75, input.strip.y);
        half3 led = SAMPLE_TEXTURE2D(_LedMap, sampler_LedMap, uv).rgb * _Intensity;
        return half4(led, saturate(max(led.r, max(led.g, led.b))));
      }
      ENDHLSL
    }
  }
}
