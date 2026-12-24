using UnityEngine;
using static UnityEngine.Mathf;
namespace NullDMG {
sealed partial class RaidView {
    bool warReady;
    public void InitializeWar(){
        if(warReady)return;
        PrepareWar();Set(shot);
    }
    public int particles;
    readonly Batch[] strips=new Batch[3],circles=new Batch[3],fills=new Batch[3];
    Batch land;
    void PrepareWar(){
        var f=new Forge();land=Add(f.Valley());
        land.material=new Material(Resources.Load<Shader>("Bastion")){enableInstancing=true};
        Equip(f);
        band=new Warband(!noDraw);
        forecast=new BattleForecast();
        int[] color={0x32C4FF,0xFF5721,0x5EF190};
        for(int k=0;k<3;k++){
            f.Box(k==2?0x2C1E31:color[k],Vector3.zero,one);
            strips[k]=Add(f.Finish("Life"));
            f.Arc(.989f,1,360,0,Forge.ColorOf(color[k],218),96);circles[k]=Add(f.Finish("Wave"),true);
            f.Arc(0,1,360,0,Forge.ColorOf(color[k],37),96);fills[k]=Add(f.Finish("Zone"),true);
        }
        warReady=true;
    }
    void Bar(Vector3 p,float hp,int side,float width){
        var center=Matrix4x4.TRS(facing*p,cam.transform.rotation,one);
        strips[2].Add(center*Matrix4x4.Scale(new Vector3(width+.08f,.064f*width+.065f,.045f)));
        if(hp>0)strips[side].Add(center*Matrix4x4.TRS(new Vector3((hp-1)*.5f*width,0,-.05f),Quaternion.identity,new Vector3(width*hp,.064f*width,.05f)));
    }
    void DrawWar(World w,float alpha){
        var s=w.siege;
        land.Add(stage);particles=0;
        float tick=w.tick+alpha;
        for(int j=0;j<3;j++){
            int control=s.flags[j]>540?0:s.flags[j]<460?1:2;
            circles[control].Add(stage*Place(new Vector3(0,.16f,(j-1)*28),8.38f));
        }
        for(int b=0;b<6;b++){
            int team=b/3,kind=b%3;
            float x=SiegeState.X(b,s.lane[b])*.01f,z=SiegeState.Z(b,s.lane[b])*.01f;
            var p=new Vector3(x,.16f,z);
            if(!SiegeState.Arrived(b,s.commanders))continue;
            if(s.hp[b]==0){shade.Add(stage*Place(p,3.62f));continue;}
            float wind=tick-s.windup[b],hit=tick-s.slam[b],charge=wind<36?wind/36:Max(0,1-hit/5);
            float scale=kind==1?1.03f:.81f;
            int hue=kind==2?2:team;
            float radius=kind==1?29.5f:kind==2?26:32.5f;
            if(wind>=0&&wind<36){
                if(kind==0){
                    var m=stage*Matrix4x4.TRS(p,Quaternion.Euler(0,s.angle[b],0),new Vector3(radius*1.32f,radius,radius));
                    warning.Add(m);edge.Add(m);edge.Add(m*Matrix4x4.Scale(one*(.12f+charge*.88f)));
                }else {
                    fills[hue].Add(stage*Place(p,radius));
                    circles[hue].Add(stage*Place(p,radius*charge));
                }
            }
            if(hit>=0&&hit<21)circles[hue].Add(stage*Place(p+up*.05f,radius*(.06f+.94f*hit/21)));
            shade.Add(stage*Place(p,scale*4.41f));
            contact.Add(stage*Place(p+new Vector3(.6f,.008f,-.4f),scale*5.15f));
            standards[team].Add(stage*Place(p+up*.03f,scale*5.56f));
            Bar(p+up*(10.31f*scale),s.hp[b]/(float)SiegeState.MaxHP,team,5.1f*scale);
        }
        // One visual response per target. All underlying hits remain in the replay.
        for(int i=0;i<w.count;i++){
            ref Actor a=ref w.units[i];
            ref SiegeState.Status state=ref s.status[i];
            if(!s.InField(i)||state.combo==0||a.hp<=0)continue;
            int kind=state.recovery>state.received?2:i>>8;
            if(tick-a.hurt<5&&state.received>40){
                float size=.91f+(tick-a.hurt)*.077f;
                circles[kind].Add(stage*Place(new Vector3(a.x*.01f,.164f,a.z*.01f),size));particles++;
            }
        }
    }
}
}
