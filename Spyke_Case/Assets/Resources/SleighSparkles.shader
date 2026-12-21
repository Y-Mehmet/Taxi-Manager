Shader "CargoFactory/SleighSparkles" {
 SubShader {
 Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "WinterLayout.hlsl"
 struct In {float4 p:POSITION;half4 c:COLOR;};
 struct Out {float4 p:SV_POSITION;half4 c:COLOR;};
 Out vert(In i){Out o;o.p=TransformWorldToHClip(WinterPosition(TransformObjectToWorld(i.p.xyz)));o.c=i.c;return o;}
 half4 frag(Out i):SV_Target{return i.c;}
 ENDHLSL
 }
 }
}