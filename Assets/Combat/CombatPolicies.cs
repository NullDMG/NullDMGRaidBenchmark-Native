using System;

namespace NullDMG {
// Each class selects an ability and a target from the same read-only actor snapshot.
// Policy objects are reused. Target scans and area checks allocate no objects.
public sealed partial class BattleForecast {
    interface ITargetPolicy { int Score(in Stats candidate,int distanceSq,int closing); }

    static int Threat(in Stats t)=>(t.role==4?320:t.role==3?190:90)+t.haste*4;
    static int Missing(in Stats t)=>1000-t.hp-t.shield+t.incoming;
    sealed class Defender:ITargetPolicy {
        public int Score(in Stats t,int d,int closing)=>
            (Threat(t)+t.power*2+t.pressure/4)*1024-d/8+2*closing;
    }
    sealed class Duelist:ITargetPolicy {
        public int Score(in Stats t,int d,int closing)=>
            (Missing(t)+(t.hp<280?250:0)+Threat(t)/2)*1024-d/12+closing;
    }
    sealed class Archer:ITargetPolicy {
        public int Score(in Stats t,int d,int closing)=>
            (Threat(t)*2+Missing(t)+t.haste*4)*1024-Math.Abs(d-1700*1700)/16+closing;
    }
    sealed class Magus:ITargetPolicy {
        public int Score(in Stats t,int d,int closing)=>
            (Threat(t)+t.pressure/2+Missing(t))*1024-d/18+closing;
    }
    sealed class Medic:ITargetPolicy {
        public int Score(in Stats t,int d,int closing)=>
            (2*Missing(t)+t.pressure-t.heal+(t.role==0?120:0))*1024-d/15+closing;
    }
    static readonly ITargetPolicy[] priorities={new Defender(),new Duelist(),new Archer(),new Magus(),new Medic()};

    // Evaluate the utility of a cast after attenuation, shields, overheal and incoming boss attacks.
    interface IAbilityEffect {
        int Value(in Stats target,int power);
    }
    sealed class Strike:IAbilityEffect {
        public int Value(in Stats target,int power){
            int landed=Math.Max(0,power-target.shield);
            return Math.Min(landed,target.hp)+(landed>=target.hp?65:0)+(target.role==4?16:0)+target.pressure/76;
        }
    }
    sealed class PiercingShot:IAbilityEffect {
        public int Value(in Stats target,int power){
            int damage=Math.Max(0,power-target.shield/2);
            return Math.Min(damage,target.hp)+(damage>=target.hp?92:0)+target.haste;
        }
    }
    sealed class BurningField:IAbilityEffect {
        public int Value(in Stats target,int power){
            int burst=power+Math.Min(power/2,target.pressure/14);
            return Math.Min(target.hp,Math.Max(0,burst-target.shield));
        }
    }
    sealed class Restoration:IAbilityEffect {
        public int Value(in Stats target,int power)=>
            Math.Min(Math.Max(0,1000-target.hp+target.incoming),power*2)+target.pressure/55;
    }
    static readonly IAbilityEffect strike=new Strike();
    static readonly IAbilityEffect[] effects={strike,strike,new PiercingShot(),new BurningField(),new Restoration()};

    // 36-tick telegraphs from the server. Positive estimates are incoming damage;
    // negative values reserve healing so another healer can switch targets.
    interface IBossMechanic {int Estimate(int dx,int dz,int heading,bool allied);}
    sealed class Cleave:IBossMechanic {
        public int Estimate(int x,int z,int heading,bool allied){
            int dist=x*x+z*z;
            if(allied||dist>3250*3250)return 0;
            // The two axes on this map are at 56 and 236 degrees.
            long dot=(829L*x+559L*z)*(heading==56?1:-1);
            return dot>0&&dot*dot>=422500L*dist?234:0;
        }
    }
    sealed class Shockwave:IBossMechanic {
        public int Estimate(int x,int z,int heading,bool allied)=>!allied&&x*x+z*z<=2950*2950?158:0;
    }
    sealed class Sanctuary:IBossMechanic {
        public int Estimate(int x,int z,int heading,bool allied)=>allied&&x*x+z*z<=2600*2600?-128:0;
    }
    static readonly IBossMechanic[] mechanics={new Cleave(),new Shockwave(),new Sanctuary()};
    void ForecastTelegraphs(SiegeState siege,int tick){
        for(int b=0;b<6;b++){
            int left=siege.windup[b]+36-tick;
            if(left<=0||!siege.BossActive(b))continue;
            int x=SiegeState.X(b,siege.lane[b]),z=SiegeState.Z(b,siege.lane[b]);
            IBossMechanic skill=mechanics[b%3];
            for(int i=0;i<N;i++){
                if((i&255)>=field||stats[i].hp<=0)continue;
                ref Motion unit=ref pose[i];
                stats[i].incoming+=skill.Estimate(unit.x+unit.vx*left-x,unit.z+unit.vz*left-z,siege.angle[b],i/256==b/3);
            }
        }
    }
}
}
