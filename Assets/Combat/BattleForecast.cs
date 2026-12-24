using System;
namespace NullDMG {
// Snapshot-driven, read-only projections. One dense row per observed player. These
// systems cannot apply damage or write to the authoritative state. All distances in cm.
public sealed partial class BattleForecast {
    const int N=512,K=4;
    struct Motion {public int x,z,vx,vz;}
    struct Stats {public int hp,shield,role,pressure,heal,haste,power,incoming;}
    public struct Plan {public int target,affected,value,x,z,dodgeX,dodgeZ,shape;}
    readonly Motion[] pose=new Motion[N], projected=new Motion[N];
    readonly Stats[] stats=new Stats[N];
    readonly int[] ids=new int[N*K],scores=new int[N*K];
    public readonly Plan[] plans=new Plan[N];
    public int pairs,areas,affected;
    public readonly BattleGrid grid=new BattleGrid();
    public readonly int[] nextX=new int[N],nextZ=new int[N];
    int updated=-1,field=256;
    public uint signature;
    static int Bound(int x,int limit)=>x>limit?limit:x< -limit?-limit:x;
    public void Run(World w,int fraction){
        pairs=areas=affected=0;
        field=w.siege.deployed;
        Snapshot(w,fraction);
        Avoidance();
        ForecastTelegraphs(w.siege,w.tick);
        RankTargets();
        ResolveAreas();
        if(updated!=w.tick)UpdatePaths(w);
    }
    void UpdatePaths(World w){
            updated=w.tick;
            grid.ResetObstacles();
            var s=w.siege;
            for(int b=0;b<6;b++)if(s.BossActive(b))grid.Block(SiegeState.X(b,s.lane[b]),SiegeState.Z(b,s.lane[b]),335);
            for(int i=0;i<N;i++){
                if((i&255)>=field)continue;
                ref Plan plan=ref plans[i];
                if(plan.target<0)continue;
                int x=plan.x,z=plan.z;
                grid.Next(i,w.tick,pose[i].x,pose[i].z,ref x,ref z);nextX[i]=x;nextZ[i]=z;
            }
    }
    void Snapshot(World w,int blend){
        for(int i=0;i<N;i++){
            if((i&255)>=field)continue;
            ref Actor a=ref w.units[i];ref SiegeState.Status s=ref w.siege.status[i];
            ref Motion p=ref pose[i];ref Stats b=ref stats[i];
            p.vx=Bound(a.x-a.lastX,32);p.vz=Bound(a.z-a.lastZ,36);
            p.x=a.x-p.vx*(256-blend)/256;p.z=a.z-p.vz*(256-blend)/256;
            b.role=SiegeState.Role(i);b.shield=a.ward;b.hp=a.hp;b.pressure=s.pressure;
            b.incoming=0;b.heal=s.recovery;b.haste=Math.Max(0,21-(w.tick-a.attack));
            b.power=(b.role<2?73:b.role==4?61:48)+(a.ward>0?9:0)-s.pressure/124;
        }
    }
    // Forecast the nearest approach in the next 12 network steps. Units above
    // collision distance are discarded before the relative-velocity calculation.
    void Avoidance(){
        for(int i=0;i<N;i++){
            if((i&255)>=field)continue;
            ref Motion a=ref pose[i];int sx=0,sz=0;
            for(int j=0;j<N;j++){
                if((j&255)>=field||i==j||stats[j].hp<=0)continue;
                ref Motion b=ref pose[j];
                int dx=a.x-b.x,dz=a.z-b.z;
                if(dx*dx+dz*dz>940*940)continue;
                int vx=a.vx-b.vx,vz=a.vz-b.vz;
                int dot=-(dx*vx+dz*vz),dt=dot>0?Math.Min(12,dot/(vx*vx+vz*vz+1)):0;
                int xx=dx+dt*vx,zz=dz+dt*vz;
                int d2=xx*xx+zz*zz;
                if(d2>190*190)continue;
                int weight=(36100-d2)/(210+dt*16);
                sx+=xx*weight/256;sz+=zz*weight/256;
            }
            ref Plan plan=ref plans[i];
            plan.dodgeX=Bound(sx,138);plan.dodgeZ=Bound(sz,138);
            ref Motion p=ref projected[i];
            p.x=a.x+a.vx*8+plan.dodgeX;p.z=a.z+a.vz*8+plan.dodgeZ;
            p.vx=Bound(a.vx+plan.dodgeX/8,32);p.vz=Bound(a.vz+plan.dodgeZ/8,36);
        }
    }
    // Circle vs segment for pillars and rock outcrops. Integer line-of-sight
    // checks stay deterministic on every machine and use the navigation map.
    static bool ClearShot(int x,int z,int dx,int dz,int distanceSq){
        var rocks=BattleGrid.Rocks;
        for(int j=0;j<rocks.Length;j+=3){
            int ox=rocks[j]-x,oz=rocks[j+1]-z;
            int along=ox*dx+oz*dz;
            if(along<=0||along>=distanceSq)continue;
            long cross=ox*dz-oz*dx,radius=rocks[j+2];
            if(cross*cross<radius*radius*distanceSq)return false;
        }
        return true;
    }
    void RankTargets(){
        for(int i=0;i<N;i++){
            if((i&255)>=field)continue;
            ref Stats me=ref stats[i];ref Motion a=ref projected[i];
            if(me.hp<=0)continue;
            ITargetPolicy priority=priorities[me.role];
            bool healer=me.role==4;
            int start=healer?i&256:256-(i&256);
            int range=me.role<2?1820:me.role==2?3320:4270;
            int row=i*K;
            for(int k=0;k<K;k++){ids[row+k]=-1;scores[row+k]=int.MinValue;}
            for(int j=start;j<start+field;j++){
                ref Stats foe=ref stats[j];if(foe.hp<=0)continue;
                ref Motion b=ref projected[j];
                int dx=b.x-a.x,dz=b.z-a.z;
                int d=dx*dx+dz*dz;
                if(d>range*range||!ClearShot(a.x,a.z,dx,dz,d))continue;
                pairs++;
                int closing=(a.vx-b.vx)*dx+(a.vz-b.vz)*dz;
                int rating=priority.Score(in foe,d,Bound(closing,50000));
                if(rating<=scores[row+K-1])continue;
                int n=row+K-1;
                while(n>row&&rating>scores[n-1]){scores[n]=scores[n-1];ids[n]=ids[n-1];n--;}
                scores[n]=rating;ids[n]=j;
            }
        }
    }
    void ResolveAreas(){
        uint h=2166136261u;
        for(int i=0;i<N;i++){
            if((i&255)>=field)continue;
            ref Stats me=ref stats[i];
            ref Plan plan=ref plans[i];
            int radius=me.role<2?465:me.role==2?580:me.role==3?780:910;
            IAbilityEffect effect=effects[me.role];
            int travel=me.role<2?1:me.role==2?6:10;
            int r2=radius*radius;
            plan.target=-1;plan.value=plan.affected=0;
            if(me.hp<=0)continue;
            for(int k=i*K;k<i*K+K;k++){
                int id=ids[k];if(id<0)break;
                ref Motion aim=ref projected[id];int x=aim.x+aim.vx*travel,z=aim.z+aim.vz*travel;
                int score=0,num=0;
                int coneScore=0,beamScore=0,coneHits=0,beamHits=0;
                int ox=projected[i].x,oz=projected[i].z,dirX=x-ox,dirZ=z-oz;
                int axisSq=dirX*dirX+dirZ*dirZ;
                int beamLength=me.role<2?1230:2360,coneLength=me.role==4?1310:1000;
                int coneDelay=me.role<2?2:4;
                for(int j=id&256,end=j+field;j<end;j++){
                    ref Motion unit=ref projected[j];
                    int dx=unit.x+unit.vx*travel-x,dz=unit.z+unit.vz*travel-z;
                    int d2=dx*dx+dz*dz;
                    ref Stats target=ref stats[j];
                    if(target.hp<=0)continue;
                    int cx=unit.x+unit.vx*coneDelay-ox,cz=unit.z+unit.vz*coneDelay-oz;
                    int ahead=cx*dirX+cz*dirZ;
                    int rangeSq=cx*cx+cz*cz;
                    if(ahead>0&&rangeSq<beamLength*beamLength){
                        long offset=cx*dirZ-cz*dirX;
                        int opportunity=effect.Value(in target,me.power);
                        if(rangeSq<coneLength*coneLength&&offset*offset*2L<(long)ahead*ahead){
                            coneScore+=opportunity;coneHits++;
                        }
                        if(offset*offset<270L*270*axisSq){
                            beamScore+=opportunity+target.pressure/46;beamHits++;
                        }
                    }
                    if(d2>r2)continue;
                    int power=me.power*(2*r2-d2)/(2*r2);
                    score+=effect.Value(in target,power);
                    num++;
                }
                areas+=3;
                int shape=0;
                coneScore=coneScore*(me.role==0?12:7)/10;
                beamScore=beamScore*(me.role==2?13:7)/10;
                if(coneScore>score){score=coneScore;num=coneHits;shape=1;}
                if(beamScore>score){score=beamScore;num=beamHits;shape=2;}
                if(score>plan.value||plan.target<0){
                    plan.value=score;plan.target=id;plan.affected=num;plan.x=x;plan.z=z;plan.shape=shape;
                }
            }
            affected+=plan.affected;
            unchecked{h=(h^(uint)(plan.value+plan.affected*4096+(plan.target+1)*65536))*16777619u;}
        }
        signature=h;
    }
}
}
