Shader "CargoFactory/WinterAir" {
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "WinterLayout.hlsl"
 struct In {float3 pos:POSITION; float2 offset:TEXCOORD0; float2 uv:TEXCOORD1; half4 tint:COLOR;};
 struct Out {float4 pos:SV_POSITION; half3 q:TEXCOORD0; half4 tint:COLOR;};
 Out vert(In i){
    Out o;
    float3 p=TransformWorldToView(WinterPosition(i.pos));
    p.xy+=i.offset;
    o.pos=mul(UNITY_MATRIX_P,float4(p,1));
    half type=round(i.uv.x*.25);
    o.q=half3(i.uv.x-4*type,i.uv.y,type);
    o.tint=i.tint;
    return o;
 }
 half4 frag(Out i):SV_Target{
    half2 a=abs(i.q.xy);
    half r=dot(a,a);
    half4 c=i.tint;
    if(i.q.z<.5)c.a*=1-smoothstep(.08,.92,r);
    else if(i.q.z<1.5)c.a*=pow(saturate(1-r),2);
    else{
        half d=sqrt(a.x)+sqrt(a.y);
        half core=1-smoothstep(.91,1.04,d);
        c.rgb+=half3(1,.61,.22)*core*(1-saturate(d*.86));
        c.a*=saturate(core+.42*pow(saturate(1-r),4));
    }
    return c;
 }
 ENDHLSL
 }
 }
}