using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace NullDMG {
sealed partial class RaidView {
    sealed class Batch {
        public Mesh mesh;
        public Material material;
        public Matrix4x4[] list=new Matrix4x4[1023];
        int count;
        public void Add(Matrix4x4 m){ list[count++]=m;if(count==list.Length)Flush(); }
        public void Flush(){
            if(count==0)return;
            Graphics.DrawMeshInstanced(mesh,0,material,list,count,null,ShadowCastingMode.Off,false,0,null,LightProbeUsage.Off);
            count=0;
        }
    }
    readonly List<Batch> batches=new List<Batch>();
    readonly Material lit,flat;
    readonly Camera cam;
    readonly Batch shade,warning,edge,ward,heal,slash;
    readonly Batch[] bolts=new Batch[5];
    public int visible, standing;
    public int shot;
    public float pitch=38,yaw=45,zoom=16.5f;
    public Vector3 aim=new Vector3(0,1.4f,0);
    static readonly Quaternion facing=Quaternion.Euler(0,45,0);
    static readonly Matrix4x4 stage=Matrix4x4.Rotate(facing);
    static readonly Vector3 up=Vector3.up,one=Vector3.one;
    static Matrix4x4 Move(Vector3 v)=>Matrix4x4.Translate(v);
    static Matrix4x4 Place(Vector3 v,float scale)=>Matrix4x4.TRS(v,Quaternion.identity,one*scale);
    Batch Add(Mesh mesh,bool overlay=false){
        var b=new Batch{mesh=mesh,material=overlay?flat:lit};batches.Add(b);return b;
    }
    public RaidView(Camera camera){
        cam=camera;cam.orthographic=true;cam.allowHDR=false;cam.allowMSAA=true;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Forge.ColorOf(0x302638);
        cam.farClipPlane=200;cam.nearClipPlane=.3f;
        lit=new Material(Resources.Load<Shader>("Ember")){enableInstancing=true};
        flat=new Material(lit){renderQueue=3000,enableInstancing=true};
        flat.SetFloat("_Depth",0);flat.SetFloat("_Fade",1);flat.SetFloat("_Src",5);flat.SetFloat("_Dst",10);
        var f=new Forge();
        int[] colors={0x75E7FF,0xFFF4AE,0xFFF09E,0xFF97FF,0x6EFFB4};
        for(int i=0;i<5;i++){
            f.Box(colors[i],Vector3.zero,new Vector3(.083f,.083f,.94f));
            f.Box(0xFFFDDD,Vector3.forward*.395f,new Vector3(.131f,.131f,.269f));
            bolts[i]=Add(f.Finish("bolt"+i));
        }
        Batch Arc(string name,float a,float b,float deg,int col,int alpha,int pieces=64){
            f.Arc(a,b,deg,0,Forge.ColorOf(col,alpha),pieces);return Add(f.Finish(name),true);
        }
        shade=Arc("Contact",0,1,360,0x271529,101,16);
        warning=Arc("Cleave",.135f,1,74,0xFA3413,112);
        edge=Arc("Flare",.989f,1,74,0xFFDA55,255);
        ward=Arc("Ward",.71f,.813f,360,0x69F4FF,239,20);
        slash=Arc("Swipe",.727f,.914f,123,0xFFF6DC,229,14);
        f.Box(0x43FFAC,Vector3.zero,new Vector3(.16f,.647f,.16f));
        f.Box(0x79FFC1,Vector3.zero,new Vector3(.57f,.169f,.17f));heal=Add(f.Finish("Heal"));
    }
    public void Set(int view) {
        shot=view;
        pitch=view==2?31:view==1?46:38;zoom=view==1?50:view==2?10.74f:view==4?17.3f:24.2f;
        yaw=view==2?32:45;
        aim=up*(view==2?3.6f:1.4f);
        if(view==2)aim+=facing*Vector3.left*9;
    }
    public void Control(){
        if(Input.GetKeyDown(KeyCode.Alpha1))Set(0);
        if(Input.GetKeyDown(KeyCode.Alpha2))Set(1);
        if(Input.GetKeyDown(KeyCode.Alpha3))Set(2);
        if(Input.GetKeyDown(KeyCode.Alpha4))Set(4);
        float scroll=Input.mouseScrollDelta.y;
        if(Input.GetMouseButton(1)){
            yaw+=3*Input.GetAxisRaw("Mouse X");pitch=Clamp(pitch-3*Input.GetAxisRaw("Mouse Y"),13,84);shot=3;
        }
        if(scroll!=0){zoom=Clamp(zoom-scroll*zoom*.078f,3,54);shot=3;}
        float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        float z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        var delta=new Vector3(x,0,z)*Time.unscaledDeltaTime*zoom;
        if(Input.GetMouseButton(2))delta+=new Vector3(-Input.GetAxisRaw("Mouse X"),0,-Input.GetAxisRaw("Mouse Y"))*.05f*zoom;
        if(delta.sqrMagnitude>0){aim+=Quaternion.Euler(0,yaw,0)*delta;shot=3;}
    }
    public void Draw(World w,float alpha) {
        if(w.siege!=null&&!warReady)InitializeWar();
        cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);cam.orthographicSize=zoom;
        cam.transform.position=aim-cam.transform.forward*70;
        if(noDraw){visible=0;standing=w.siege.up[0]+w.siege.up[1];return;}
        float tick=w.tick+alpha,t=tick/30;
        DrawWar(w,alpha);
        visible=standing=0;
        const float scale=1;
        Vector3 rightAxis=cam.transform.right,topAxis=cam.transform.up;
        for(int i=0;i<w.count;i++){
            if(!w.siege.InField(i))continue;
            ref Actor a=ref w.units[i];int role=SiegeState.Role(i);
            int faction=i/256;
            float x=Lerp(a.lastX,a.x,alpha)*.01f,z=Lerp(a.lastZ,a.z,alpha)*.01f;
            var p=new Vector3(x,.086f,z);
            Vector3 rel=facing*p+up*scale-aim;
            if(a.hp>0)standing++;
            if(Abs(Vector3.Dot(rel,rightAxis))<cam.aspect*zoom+scale&&Abs(Vector3.Dot(rel,topAxis))<zoom+scale)visible++;
            else continue;
            float age=tick-a.attack,swing=age<11?Sin(PI*age/11):0;
            float walk=Sin(i*11.3f+t*9),speed=Clamp01((Abs(a.x-a.lastX)+Abs(a.z-a.lastZ))*.097f);
            var dir0=new Vector3(faction==0?1:-1,0,0);
            if(age<18){
                ref Actor target=ref w.units[a.target];
                dir0=new Vector3(target.x*.01f-x,0,target.z*.01f-z);
            }
            var rot=dir0.sqrMagnitude<.001f?Quaternion.identity:Quaternion.LookRotation(dir0);
            var baseM=stage*Matrix4x4.TRS(p,rot,one*scale);
            shade.Add(baseM*Matrix4x4.TRS(new Vector3(.091f,0,-.136f),Quaternion.identity,new Vector3(.669f,1,.538f)));
            contact.Add(baseM*Matrix4x4.TRS(new Vector3(0,.01f,0),Quaternion.identity,new Vector3(.95f,1,.85f)));
            if(a.hp>0)standards[faction].Add(baseM*Move(up*.083f));
            Attach(i,role,faction,swing,walk*speed);
            if(a.hp==0)continue;
            if(zoom<17&&(a.hp<640||i==inspected))Bar(p+up*2.46f,a.hp*.001f,faction,1.17f);
            if(a.ward>0)ward.Add(baseM*Move(up*.07f));
            if(tick-a.heal<6&&a.hp<830)heal.Add(baseM*Place(up*(2.13f+(tick-a.heal)*.072f),.56f));
            if(age<11&&role<2)slash.Add(baseM*Matrix4x4.TRS(up*1.27f,Quaternion.Euler(12,age*13-61,22),one*1.31f));
            if(age>=0&&age<14&&role>=2){
                float u=age/14;Vector3 start=p+up*1.38f*scale;
                ref Actor target=ref w.units[a.target];
                Vector3 dest=new Vector3(target.x*.01f,1,target.z*.01f);
                var dir=dest-start;
                if(dir.sqrMagnitude>.016f){
                    var at=start+dir*u+up*(Sin(PI*u)*1.19f);
                    bolts[role].Add(stage*Matrix4x4.TRS(at,Quaternion.LookRotation(dir),one*.76f));
                }
            }
        }
        // Indexed iteration avoids enumerator cleanup in the frame loop.
        for(int i=0;i<batches.Count;i++)batches[i].Flush();
    }
}
}
