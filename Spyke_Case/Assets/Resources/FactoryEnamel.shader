Shader "CargoFactory/Enamel" {
 Properties { [MainColor] _Paint ("Fleet paint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "WinterLayout.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Paint;
 CBUFFER_END
 struct Input {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0;};
 struct Surf {float4 pos:SV_POSITION; float4 rgb:TEXCOORD0;float2 uv:TEXCOORD1;float3 normal:TEXCOORD2;float3 world:TEXCOORD3;};
 Surf vert(Input i){
  Surf o;
  o.world=TransformObjectToWorld(i.vertex.xyz);
  float3 framed=WinterPosition(o.world);
  // FactoryMesh.Tile uses UV.x 4..5. Keep every column aligned up to the bays.
  if(i.uv.x>3 && i.uv.x<7) framed.x=o.world.x;
  o.pos=TransformWorldToHClip(framed);
  o.normal=TransformObjectToWorldNormal(i.normal);
  o.rgb=float4(lerp(_Paint.rgb*i.color.rgb,i.color.rgb,i.color.a),1-i.color.a);
  o.uv=i.uv;
  return o;
 }
 float4 frag(Surf i):SV_Target {
  float3 n=normalize(i.normal);
  float visibility=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
  float3 shade=lerp(float3(.32,.38,.49),float3(1,1,1),visibility);
  float3 key=normalize(float3(-.46,1,.32));
  float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
  if(i.uv.x < -1){


     float3 albedo=i.rgb.rgb;
     float lambert=saturate(dot(n,key)*.68+.38);
     float3 diffuse=albedo*lerp(float3(.25,.25,.34),float3(1.39,1.28,1.16),lambert);
     float edge=pow(1-saturate(dot(n,eye)),3);
     float gleam=saturate(dot(n,normalize(key+eye)));
     float metal=step(.72,albedo.r)*step(.19,albedo.g)*step(albedo.b,.085);
     float3 outColor=diffuse+(.075+.42*metal)*pow(gleam,20)+(.17+.92*metal)*pow(gleam,75);
     outColor+=float3(.53,.7,1)*edge*(.12+.35*metal);
     outColor+=albedo*pow(saturate(dot(n,float3(.53,.58,.6))),5)*.6;
     return float4(outColor*lerp(shade,1,.36),1);
  }
  if(i.uv.x>7){
     float state=floor(i.uv.y*.5);
     float2 xy=(i.uv.yx-float2(state*2+.5,8.5))*2;
     float2 q=abs(xy);
     float2 d=q-float2(.692,.634);
     float border=length(max(d,0))+min(0,max(d.x,d.y))-.17;
     clip(.117-border);
     float edge=abs(border);
     float active=step(.5,state);
     float busy=step(1.5,state);
     float3 led=lerp(float3(.009,.41,1.95),float3(1.72,.48,.012),busy);
     float3 pan=lerp(float3(.135,.19,.29),float3(.031,.076,.151),active);
     pan*=.88+.21*xy.y+.19*dot(xy,xy);
     pan=lerp(pan,float3(.038,.063,.106),smoothstep(-.012,.045,border));
     pan+=float3(.16,.21,.29)*(1-smoothstep(.01,.049,abs(border-.067)));
     float axis=d.x>d.y?xy.y:xy.x;
     float dash=1-smoothstep(.288,.398,abs(frac(axis*3+.5)-.5));
     float ledStrip=1-smoothstep(.028,.055,edge);
     float pulse=.87+.13*sin(_Time.y*4.5);
     pan+=led*active*(1.07*exp2(-edge*5.8)+ledStrip*1.94)*pulse;
     pan+=lerp(float3(.71,.86,1.02),float3(1.32,1.54,1.7),active)*ledStrip*dash;
     // Small alignment marks keep inactive bays distinct from selectable ones.
     float crossMark=(1-smoothstep(.04,.08,abs(q.x-q.y)))*(1-smoothstep(.19,.24,max(q.x,q.y)));
     pan+=float3(.19,.24,.32)*crossMark*(1-active);
     float arrow=(1-smoothstep(.044,.086,abs(xy.y+q.x-.235)))*(1-smoothstep(.22,.29,q.x));
     arrow=max(arrow,(1-smoothstep(.052,.087,q.x))*(1-smoothstep(.21,.27,abs(xy.y+.08))));
     pan+=led*arrow*active*(1-busy)*.88;
     pan=lerp(pan,float3(.066,.097,.15),smoothstep(.055,.116,border));
     return float4(pan*lerp(shade,1,active*.47),1);
  }
  if(i.uv.x>3){
     // Rounded porcelain insets, a cool steel joint and a thin upper bevel.
     float2 st=(i.uv.yx-float2(.5,4.5))*2;
     float2 corner=abs(st)-.845;
     float d=.145-length(max(corner,0))-min(0,max(corner.x,corner.y));
     float2 dir=normalize(max(corner,.0001)*sign(st)+.00001);
     float shine=saturate(dot(dir,float2(-.54,.84)));
     float aa=max(.007,fwidth(d)*.53);
     float2 pos=i.world.xz*float2(.21,.088)+float2(.03,.21);
     float sky=saturate(1-dot(pos,pos));
     float3 panel=i.rgb.rgb*(.83+.27*sky+.067*st.y-.048*st.x);
     panel*=1-.077*dot(st,st);
     float lip=1-smoothstep(.008,.048,d);
     panel=lerp(panel,panel*(.59+.49*shine)+shine*.51,lip);
     float3 joint=float3(.068,.095,.151);
     return float4(lerp(joint,panel,smoothstep(-aa,aa,d))*shade,1);
  }
  float coach=step(3,i.uv.y);
  float2 xy=(i.uv-float2(0,4*coach))*2-1;
  float2 q=abs(xy);
  float edge=max(q.x,q.y);
  float top=saturate(n.y);
  float light=saturate(dot(n,key));
  float3 base=i.rgb.rgb;
  float3 p=i.world;
  float paint=i.rgb.a;
  float gold=step(.88,base.r)*step(.17,base.g)*(1-step(.095,base.b))*(1-paint);
  float neutral=1-saturate(abs(base.r-base.b)*2.8);
  float2 center=(p.xz-float2(0,-2.5))*float2(.21,.115);
  float sky=saturate(1-dot(center,center)*.6);
  float3 lit=base*(float3(.25,.30,.41)+light*float3(1.11,1.04,.99));
  float bevel=saturate(4*top*(1-top));
  float inset=1-.13*dot(q,q)-.26*smoothstep(.9,1.,edge);
  lit*=lerp(.57,1.08,sky)*inset;
  // Long softbox reflection on lacquer, narrow strip on polished brass.
  float stripe=1-smoothstep(.015,.35,abs(xy.x+xy.y*.34+.58));
  float rim=smoothstep(.935,.994,edge);
  float3 coating=base*(.56+.98*light+.23*top+.17*xy.y);
  coating+=float3(.69,.85,1)*(.11*stripe*stripe+.23*rim+.19*bevel)*top;
  coating+=base*.28*saturate(dot(n,float3(.85,.4,-.31)));
  if(coach>.5){
     // Lacquered wood, with a broad skylight reflection and fine edge light.
     float band=1-smoothstep(.03,.31,abs(xy.y+.16*xy.x-.78));
     float recess=smoothstep(.69,1.,edge);
     float3 pigment=pow(max(base,.0001),float3(1.19,1.16,1.12));
     coating=pigment*(.48+light*.89+top*.29+.26*xy.y)*(1-.42*recess);
     coating+=float3(.68,.84,1)*(.18*band*band+.04*stripe*stripe+.31*rim)*top;
     coating+=float3(.96,.91,.74)*bevel*.43;
  }
  lit=lerp(lit,coating,paint);
  float3 brass=float3(1.65,.58,.015)*(.34+light+.22*xy.y);
  brass+=float3(1,.8,.39)*(.54*stripe*stripe+.38*rim+.51*bevel)*(.18+.82*top);
  lit=lerp(lit,brass,gold);
  float steel=(1-paint)*(1-gold)*neutral;
  lit+=steel*(.17*bevel+.046*rim*top+.013*stripe*top);
  float white=step(.75,min(base.r,min(base.g,base.b)));
  lit+=base*white*.94;
  float2 screen=abs(i.pos.xy/_ScaledScreenParams.xy*2-1);
  lit*=1-.32*smoothstep(.59,1.,screen.x)*(1-paint);
  lit*=lerp(shade,1,.25*paint+.16*gold);
  // Satin keeps a warm bounce even on the unlit face of a present.
  float satin=step(.97,base.r)*step(.72,base.g)*step(.31,base.b)*(1-step(.41,base.b))*(1-paint);
  lit=lerp(lit,float3(1,.73,.33)*(.79+.48*top+.14*xy.y+.22*stripe)*lerp(shade,1,.78),satin);
  // Cool reflected snow on the railings and warm cottage windows.
  float2 delta=float2(abs(p.x)-4.08,clamp(round((p.z+6.9)/3.55),0,2)*3.55-6.9-p.z);
  float frost=saturate(1-length(delta*float2(1.7,1.14)));
  lit+=float3(.07,.14,.23)*frost*frost;
  float2 pane=float2(abs(p.x-3.96)-.335,p.y-.51);
  float hearth=saturate(1-length(pane)*3.52)*saturate(1-abs(p.z-2.50)*6.);
  lit+=float3(2.7,1.34,.27)*hearth*hearth;
  // Alternating amber and red bulbs on the two short garlands.
  float rail=1-smoothstep(.12,.29,abs(abs(p.x)-3.93));
  float lz=min(abs(p.z+6.875),abs(p.z+1.075));
  float along=saturate(1-abs(frac(lz*3.24324+.5)-.5)*2.0);
  float bulbs=rail*saturate((1.03-lz)*8)*along*along;
  lit+=float3(1,.35,.045)*bulbs*.37;
  return float4(lit,1);
 }
 ENDHLSL
 }
 Pass {
 Name "ShadowCaster"
 Tags { "LightMode"="ShadowCaster" }
 ColorMask 0
 ZWrite On
 HLSLPROGRAM
 #pragma vertex castVert
 #pragma fragment castFrag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Paint;
 CBUFFER_END
 float3 _LightDirection;
 float4 castVert(float3 p:POSITION,float3 normal:NORMAL):SV_POSITION {
    float3 world=TransformObjectToWorld(p);
    return TransformWorldToHClip(ApplyShadowBias(world,TransformObjectToWorldNormal(normal),_LightDirection));
 }
 float4 castFrag():SV_Target { return 0; }
 ENDHLSL
 }
 }
}
