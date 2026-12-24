Shader "NullDMG/Champion" {
Properties { _MainTex ("Albedo",2D)="white"{} _Team("Livery",Color)=(1,1,1,1) _Giant("Giant",Float)=0 }
SubShader {
 Tags {"RenderType"="Opaque"}
 Pass{
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Team;
 float _Giant;
 struct Input {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
 struct Vary { float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 eye:TEXCOORD2;};
 Vary vert(Input v){
 Vary o;
 o.p=UnityObjectToClipPos(v.vertex);
 o.n=UnityObjectToWorldNormal(v.normal);
 o.uv=v.uv;
 o.eye=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
 return o;
 }
 half4 frag(Vary i):SV_Target{
 float3 c=tex2D(_MainTex,i.uv).rgb;
 float3 N=normalize(i.n);
 float3 eye=normalize(i.eye);
 float3 sun=normalize(float3(-.67,.92,-.24));
 float key=saturate(dot(N,sun));
 float spec=pow(saturate(dot(N,normalize(sun+eye))),22.);
 float rim=pow(1.-saturate(dot(N,eye)),3.);
 float red=saturate((c.r-c.g-.048)*5);
 float green=saturate((c.g-c.r-.008)*9);
 float cloth=saturate(green+red+max(0.,c.b-c.g)*6);
 float power=max(max(c.r,c.g),c.b);
 float3 albedo=lerp(c,_Team.rgb*(.28+power*1.17),cloth*(.88-_Giant*.38));
 float3 lit=albedo*(float3(.72,.76,.84)+key*float3(.58,.52,.47));
 lit+=spec*float3(.28,.24,.21)+_Team.rgb*(.05+rim*.32);
 lit+=smoothstep(.52,.96,power)*c*.17;
 lit=lit/(1+.18*lit);
 return half4(lit,1);
 }
 ENDCG
 }
}
}
