using System;
namespace NullDMG {
// Fixed-archetype ECS. The observer decodes commands and outcomes, then resolves
// its status, presentation and score components once per tick in entity order.
public sealed class SiegeState {
    // March for 6 s, then a reinforcement every 60 network steps, regardless of rendering speed.
    public static readonly int[] StageSeconds={0,6,8,10,12,14,16,28,120};
    public static readonly int[] Strength={16,16,32,64,128,192,256,256};
    public static readonly int[] Leaders={0,0,0,1,2,3,3,3};
    public static int Stage(int tick){
        int index=0;
        while(index<Strength.Length-1&&tick>=StageSeconds[index+1]*RaidTape.Hz)index++;
        return index;
    }
    public struct Status { public int pressure,combo,expiry,shieldFlash,received,recovery; }
    public struct Skill {public int target,started,kind,boost;}
    public const int MaxHP=42000;
    public readonly Status[] status;
    public readonly Skill[] skills;
    public readonly int[] flags={500,500,500},hp=new int[6],windup=new int[6],slam=new int[6],angle=new int[6],lost=new int[2],deaths=new int[2],lane=new int[6],up=new int[2];
    public int casts,ultimates,bossDamage,dispatched;
    public bool ramp;
    public int deployed,commanders;
    public bool InField(int i)=>(i&255)<deployed;
    public bool BossActive(int i)=>Arrived(i,commanders)&&hp[i]>0;
    public static bool Arrived(int boss,int count)=>count>(boss%3==1?0:boss%3==0?1:2);
    public void Deploy(Actor[] actors,int perTeam,int bosses,int tick){
        int stage=Stage(tick);
        if(!ramp||perTeam<=deployed||perTeam!=Strength[stage]||bosses!=Leaders[stage]||tick!=StageSeconds[stage]*RaidTape.Hz)
            throw new System.IO.InvalidDataException("Invalid reinforcement");
        for(int team=0;team<2;team++)for(int i=deployed;i<perTeam;i++){
            ref Actor a=ref actors[i+team*256];
            a.lastX=a.x;a.lastZ=a.z;
        }
        deployed=perTeam;commanders=bosses;
    }
    public static int Role(int id)=>(id%16)*5/16;
    public static int X(int id,int phase)=>(id<3?-1:1)*(1010+(1000-phase)*37/10);
    public static int Z(int id,int phase)=>(id%3-1)*(2800-17*phase/10);
    public SiegeState(int count){
        if(count!=512)throw new System.IO.InvalidDataException("Siege requires 256 vs 256");
        status=new Status[count];skills=new Skill[count];
        for(int i=0;i<6;i++){hp[i]=MaxHP;windup[i]=slam[i]=-999;}
        for(int i=0;i<count;i++)skills[i].started=-999;
    }
    public void Titan(int id,int phase,int tick,int health){
        if(hp[id]>0&&health==0)lost[id/3]++;
        hp[id]=health;lane[id]=phase;
    }
    public void Cast(int id,int target,int tick,int v){
        skills[id]=new Skill{target=target,started=tick,kind=v&7,boost=v>>3};casts++;
    }
    public void Impact(int id,int target,int tick,int v,bool heal){
        ref Status s=ref status[target];
        s.combo++;s.expiry=tick+19;
        if(heal)s.recovery+=v;else s.received+=v;
        effects[heal?2:Role(id)==3?1:0].Apply(ref s,tick,v);dispatched++;
    }
    interface IEffect { void Apply(ref Status s,int t,int power); }
    sealed class Physical:IEffect { public void Apply(ref Status s,int t,int v){s.pressure=Math.Min(1000,s.pressure+v);} }
    sealed class Fire:IEffect { public void Apply(ref Status s,int t,int v){s.pressure=Math.Min(1000,s.pressure+v*2);s.shieldFlash=t+6;} }
    sealed class Recovery:IEffect { public void Apply(ref Status s,int t,int v){s.pressure=Math.Max(0,s.pressure-v);} }
    readonly IEffect[] effects={new Physical(),new Fire(),new Recovery()};
    public int Resolve(Actor[] actors,int t){
        int h=17;up[0]=up[1]=0;
        unchecked{
            for(int i=0;i<actors.Length;i++){
                if(!InField(i))continue;
                ref Status s=ref status[i];
                if(actors[i].hp>0)up[i/256]++;
                if(actors[i].down==t)deaths[i/256]++;
                if(t>=s.expiry){s.combo=s.received=s.recovery=0;}
                s.pressure=Math.Max(0,s.pressure-3);
                h=h*31+s.pressure+s.combo*1024+skills[i].target*32768;
            }
            if(ramp)h=h*31+deployed+commanders*1024;
            for(int i=0;i<6;i++)h=h*31+hp[i]+lane[i]*65536+windup[i]+slam[i];
            for(int i=0;i<3;i++)h=h*31+flags[i];
            return h+dispatched+bossDamage;
        }
    }
}
}
