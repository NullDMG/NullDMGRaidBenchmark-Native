Shader "NullDMG/Bastion" {
SubShader{
Tags { "RenderType"="Opaque" }
Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#pragma multi_compile_instancing
#include "UnityCG.cginc"
struct a {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct v {float4 p:SV_POSITION;float3 world:TEXCOORD0; float3 n:TEXCOORD1;half4 color:COLOR;};
float hash(float2 x){float3 p=frac(float3(x.xyx)*float3(.1031,.103,.0973));p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
float noise(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1.),f.x),f.y);
}
v vert(a i){
    UNITY_SETUP_INSTANCE_ID(i);v o;
    o.p=UnityObjectToClipPos(i.vertex);o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.n=UnityObjectToWorldNormal(i.normal);o.color=i.color;return o;
}
half4 frag(v i):SV_Target{
    float3 n=normalize(i.n);
    float2 pos=float2(i.world.x-i.world.z,i.world.z+i.world.x)*.70710678;
    float2 uv=pos+i.world.y*float2(.6,1.1);
    float3 c=i.color.rgb;
    float grain=noise(uv*7.8)*.088+noise(uv*1.28)*.14+noise(uv*.38)*.17;
    if(i.color.a<.25){
        float water=noise(uv*float2(.71,2.1)+_Time.y*.43)+.6*noise(uv*float2(1.7,5.2)-_Time.y*.49);
        c=lerp(float3(.054,.194,.26),float3(.098,.47,.52),water*.84);
        c+=.29*smoothstep(1.22,1.33,water);
        return half4(c,1);
    }
    if(i.color.a<.6){
        float2 u=pos*float2(.56,.84)+.047*noise(uv*3.9);
        u.x+=floor(u.y)*.5;
        float2 r=abs(frac(u)-.5);
        float gap=smoothstep(.458,.496,max(r.x,r.y));
        float tone=hash(floor(u))*.15;
        float road=1-smoothstep(14.,24.,abs(pos.x)+.21*abs(pos.y)+3.7*noise(uv*.27));
        float moss=smoothstep(.47,.76,noise(uv*.188)+noise(uv*1.67)*.259-road*.32);
        c=lerp(float3(.316,.358,.306),float3(.537,.487,.418),road);
        c=lerp(c,float3(.20,.296,.185),moss);
        c*=.98+tone-.27*gap+.105*smoothstep(.442,.452,max(r.x,r.y))*(1-gap);
    }
    float key=saturate(dot(n,normalize(float3(-.9,1.38,.2))));
    float3 light=half3(.56,.624,.71)+key*float3(.57,.48,.37);
    float3 lit=c*light*(.79+grain);
    lit+=saturate(c.r-.87)*1.3*c;
    float d=distance(i.world,_WorldSpaceCameraPos);
    lit=lerp(lit,float3(.34,.44,.52),saturate((d-85)*.007));
    return half4(lit,1);
}
ENDCG
}
}
}
