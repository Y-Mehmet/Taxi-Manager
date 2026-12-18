Shader "CargoFactory/Contact" {
 SubShader {
 Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off
 Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "WinterLayout.hlsl"
 struct In {float4 p:POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Out {float4 p:SV_POSITION;half2 q:TEXCOORD0;};
 Out vert(In i){UNITY_SETUP_INSTANCE_ID(i);Out o;o.p=TransformWorldToHClip(WinterPosition(TransformObjectToWorld(i.p.xyz)));o.q=i.uv*2-1;return o;}
 half4 frag(Out i):SV_Target {
   half2 d=max(abs(i.q)-half2(.36,.39),0);
   half v=1-smoothstep(.015,.504,length(d));
   half core=1-smoothstep(.04,.28,length(d));
   return half4(.006,.012,.033,v*.42+core*.38);
 }
 ENDHLSL
 }
 }
}
