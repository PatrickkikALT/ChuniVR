Shader "ChuniVR/Billboard LEDs" {
  Properties {
    [MainTexture] _BaseMap ("LED Cutout", 2D) = "white" {}
    [MainColor] _BaseColor ("Unlit LED Tint", Color) = (0.4, 0.4, 0.4, 1)
    [NoScaleOffset] _LedMap ("LED Colors", 2D) = "black" {}
    _LedGrid ("LED Grid Scale (XY) Offset (ZW)", Vector) = (1, 1, 0, 0)
    _Intensity ("Intensity", Range(0, 8)) = 1
  }

  SubShader {
    Tags {
      "RenderType" = "Opaque"
      "Queue" = "Geometry"
      "RenderPipeline" = "UniversalPipeline"
    }

    Pass {
      Name "Unlit"

      HLSLPROGRAM
      #pragma vertex Vert
      #pragma fragment Frag
      #pragma multi_compile_instancing

      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

      TEXTURE2D(_BaseMap);
      SAMPLER(sampler_BaseMap);
      TEXTURE2D(_LedMap);
      SAMPLER(sampler_LedMap);

      CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        float4 _LedGrid;
        half _Intensity;
      CBUFFER_END

      struct Attributes {
        float4 positionOS : POSITION;
        float2 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
      };

      struct Varyings {
        float4 positionCS : SV_POSITION;
        float4 uv : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
      };

      Varyings Vert(Attributes input) {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
        output.uv.xy = TRANSFORM_TEX(input.uv, _BaseMap);
        output.uv.zw = input.uv * _LedGrid.xy + _LedGrid.zw;
        return output;
      }

      half4 Frag(Varyings input) : SV_Target {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        half4 cutout = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
        half3 led = SAMPLE_TEXTURE2D(_LedMap, sampler_LedMap, input.uv.zw).rgb * _Intensity;
        return half4((cutout.rgb * _BaseColor.rgb + led) * cutout.a, 1);
      }
      ENDHLSL
    }
  }
}
