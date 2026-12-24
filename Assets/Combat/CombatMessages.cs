using System.IO;

namespace NullDMG {
// Snapshot movement is decoded in bulk. Ordered combat deltas must be applied exactly
// once in wire order, including absorb-before-hit and raise-before-ward pairs.
internal interface ICombatHandler {
    void Apply(World w, Op op, int source, int target, int value);
}

internal static class CombatMessages {
    static readonly ICombatHandler[] routes=CreateRoutes();
    static ICombatHandler[] CreateRoutes(){
        var table=new ICombatHandler[(int)Op.Deploy+1];
        void Bind(ICombatHandler handler,params Op[] ops){
            for(int i=0;i<ops.Length;i++)table[(int)ops[i]]=handler;
        }
        Bind(new Deployment(),Op.Profile,Op.Deploy);
        Bind(new Objectives(),Op.Capture,Op.Titan,Op.Windup,Op.Slam);
        Bind(new Shield(),Op.Ward,Op.Absorb,Op.Expire);
        Bind(new Life(),Op.Down,Op.Raise);
        Bind(new Casting(),Op.Cast);
        Bind(new Damage(),Op.Impact,Op.Harm,Op.SiegeHit);
        Bind(new Healing(),Op.Restore);
        return table;
    }
    public static void Dispatch(World w,Op op,int id,int target,int v){
        if((int)op>=routes.Length||routes[(int)op]==null)
            throw new InvalidDataException("Unknown combat event");
        routes[(int)op].Apply(w,op,id,target,v);
    }
    sealed class Deployment:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            if(op==Op.Deploy){w.siege.Deploy(w.units,v,target,w.tick);return;}
            if(w.tick!=0||v!=2)throw new InvalidDataException("Unexpected deployment profile");
            w.siege.ramp=true;
        }
    }
    sealed class Objectives:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            var s=w.siege;
            switch(op){
                case Op.Capture:s.flags[id]=v;break;
                case Op.Titan:s.Titan(id,target,w.tick,v);break;
                case Op.Windup:s.windup[id]=w.tick;s.angle[id]=v;break;
                case Op.Slam:s.slam[id]=w.tick;s.ultimates++;break;
            }
        }
    }
    sealed class Shield:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            ref Actor a=ref w.units[id];
            if(op==Op.Absorb){a.ward-=v;w.absorbs+=v;return;}
            a.ward=op==Op.Ward?v:0;
        }
    }
    sealed class Life:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            ref Actor a=ref w.units[id];
            if(op==Op.Down){a.down=w.tick;a.hp=a.ward=0;w.deaths++;}
            else{a.raised=w.tick;a.hp=v;w.revives++;}
        }
    }
    sealed class Casting:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            ref Actor a=ref w.units[id];
            a.attack=w.tick;a.target=target;
            w.siege.Cast(id,target,w.tick,v);
        }
    }
    sealed class Damage:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            if(op==Op.Harm){
                w.units[id].hp-=v;w.units[id].hurt=w.tick;w.taken+=v;return;
            }
            w.damage+=v;w.hits++;
            if(op==Op.SiegeHit)w.siege.bossDamage+=v;
            else{w.units[target].hp-=v;w.units[target].hurt=w.tick;w.taken+=v;}
            w.siege.Impact(id,target,w.tick,v,false);
        }
    }
    sealed class Healing:ICombatHandler {
        public void Apply(World w,Op op,int id,int target,int v){
            w.units[target].hp+=v;w.units[target].heal=w.tick;
            w.healing+=v;w.heals++;w.siege.Impact(id,target,w.tick,v,true);
        }
    }
}
}
