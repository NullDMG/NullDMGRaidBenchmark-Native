Shader "NullDMG/Ember" {
 Properties { _Fade("Overlay",Float)=0 _Depth("Depth",Float)=1 _Src("Src",Float)=1 _Dst("Dst",Float)=0 }
 SubShader {
 Pass {
 Cull Off ZWrite [_Depth] Blend [_Src] [_Dst]
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.5
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct app {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct screen {float4 vertex:SV_POSITION; half4 color:COLOR;};
 float _Fade;
 screen vert(app v) {
    UNITY_SETUP_INSTANCE_ID(v);
    screen o;
    o.vertex=UnityObjectToClipPos(v.vertex);
    float3 n=UnityObjectToWorldNormal(v.normal);
    float sun=saturate(dot(n,normalize(float3(-.75,.88,-.14))));
    float sky=saturate(n.y);
    float3 l=half3(.61,.60,.69)+sun*half3(.44,.40,.32)+sky*half3(.19,.2,.19);
    float3 c=v.color.rgb;
    float glow=step(.975,c.r)*step(.26,c.g);
    float3 shaded=c*l+half3(.04,.025,.021)*sun+half3(.113,.035,.009)*saturate(-n.y);
    o.color=half4(lerp(shaded,c,max(glow,_Fade)),v.color.a);
    return o;
 }
 half4 frag(screen i):SV_Target {return i.color;}
 ENDCG
 }
 }
}
