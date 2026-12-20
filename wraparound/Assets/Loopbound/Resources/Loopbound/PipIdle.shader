Shader "Loopbound/PipIdle" {
 Properties {
  [PerRendererData] _MainTex ("Pip", 2D) = "white" {}
  _Pose ("Look XY, blink, feeler", Vector) = (0,0,0,0)
  _Spring ("Compression", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Pose;
   float _Spring; float4 _Feet, _Balance;
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   V vert(appdata_base v){
    V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; return o;
   }
   // Joint coordinates are in the 1254-square Hero illustration, Y down.
   float2 eye(float2 p, float2 center, float radius){
    float2 d=p-center;
    float weight=1-smoothstep(32,57,abs(d.x));
    weight*=1-smoothstep(radius+9,radius+30,abs(d.y));
    d-=_Pose.xy*weight;
    float lid=lerp(1,.11,_Pose.z);
    float a=abs(d.y);
    float b=radius+7;
    float sampleY=min(a/lid,b)+max(0,a-b*lid)*(19/(b+19-b*lid));
    d.y=lerp(d.y,sign(d.y)*sampleY,weight*(1-smoothstep(b+12,b+19,a)));
    return center+d;
   }
   float2 turn(float2 v,float a){
    float c=cos(a),s=sin(a);
    return float2(c*v.x+s*v.y,c*v.y-s*v.x);
   }
   fixed4 paint(float2 q){
    return tex2D(_MainTex,float2(q.x,1254-q.y)/1254);
   }
   // Separate rigid boots and telescoping springs. The supporting sole remains
   // fixed in world space while the other boot rolls through its stride.
   fixed4 leg(float2 pointPx,float2 stepPx,float nearFoot){
    float2 ankle=lerp(float2(757,1011),float2(409,1015),nearFoot);
    float2 delta=float2(stepPx.x,-stepPx.y);
    float angle=.16*stepPx.y/58*_Balance.y*(1-2*nearFoot);
    float2 q=turn(pointPx-ankle-delta,angle)+ankle;
    fixed4 boot=paint(q);
    float side=lerp(q.x-611,611-q.x,nearFoot);
    boot.a*=saturate(side)*smoothstep(983,988,q.y);
    float2 top=ankle+float2(22,-96+_Spring+_Balance.x*(ankle.x-630));
    float2 bottom=ankle+delta;
    float u=saturate((pointPx.y-top.y)/max(1,bottom.y-top.y));
    float dx=pointPx.x-lerp(top.x,bottom.x,u);
    float ridge=sin(17*u+.002*dx);
    float width=64+ridge*4;
    float3 copper=lerp(float3(.10,.085,.10),float3(.65,.42,.28),(.54+.43*ridge)*saturate(1-abs(dx+18)/83));
    float metal=saturate(width-abs(dx))*step(top.y-12,pointPx.y)*step(pointPx.y,bottom.y+17);
    return fixed4(lerp(copper,boot.rgb,boot.a),max(metal,boot.a));
   }
   fixed4 frag(V i):SV_Target {
    float2 p=float2(i.uv.x,1-i.uv.y)*1254;
    float2 screenPx=p;
    float2 hip=float2(630,935);
    p=turn(p-hip-float2(0,_Spring),_Balance.x)+hip;
    float rim=961-.00027*(p.x-640)*(p.x-640);
    float shell=1-smoothstep(rim-2,rim+1,p.y);
    // Small counter-swing at the wrist opposite the leading boot.
    float reach=1-smoothstep(36,188,length(p-float2(678,865)));
    p.xy-=float2(28,-11)*reach*_Balance.y;
    float2 pivot=float2(694,184);
    float2 v=p-pivot;
    float angle=_Pose.w*smoothstep(-10,46,v.x-v.y)*(1-smoothstep(177,215,p.y));
    float s=sin(angle), c=cos(angle);
    p=pivot+float2(c*v.x+s*v.y,c*v.y-s*v.x);
    p=eye(p,float2(804,536),37);
    p=eye(p,float2(936,491),45);
    fixed4 col=tex2D(_MainTex,float2(p.x,1254-p.y)/1254);
    float2 lamp=(p-float2(864,699))/51;
    col.rgb+=float3(.08,.72,.61)*exp(-dot(lamp,lamp)*2)*(.52+.45*sin(_Time.y*3));
    col.a*=shell;
    if(screenPx.y>830){
     fixed4 farBoot=leg(screenPx,_Feet.zw,0);
     fixed4 nearBoot=leg(screenPx,_Feet.xy,1);
     fixed4 feet=fixed4(lerp(farBoot.rgb,nearBoot.rgb,nearBoot.a),max(farBoot.a,nearBoot.a));
     col.rgb=lerp(feet.rgb,col.rgb,col.a);
     col.a=max(feet.a,col.a);
    }
    return col;
   }
   ENDCG
  }
 }
}
