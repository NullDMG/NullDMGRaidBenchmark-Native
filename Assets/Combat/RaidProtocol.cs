using System;
using System.IO;
using System.Net.Sockets;
using System.Diagnostics;

namespace NullDMG {
// Preserve wire IDs and checksum slots so the recorded deployment can be replayed unchanged.
public enum Op : byte { Harm=2, Ward, Absorb, Expire, Down, Raise, Cast=11, Impact, Restore, Capture, Titan, Windup, Slam, SiegeHit, Profile, Deploy }
public struct Actor {
    public int x,z,lastX,lastZ,hp,ward,attack,hurt,heal,raised,target,down;
    public bool online;
}
public sealed class World {
    public Actor[] units;
    public SiegeState siege;
    public int count,tick=-1,online,active,events,hits,deaths,revives,absorbs,heals;
    public long damage,healing,taken;
    public uint sequence=2166136261, state;
    public World(int n) {
        count=n; units=new Actor[n];
        for(int i=0;i<n;i++) units[i]=new Actor{hp=1000,attack=-999,hurt=-999,heal=-999,raised=-999,down=-999};
    }
    // Sequence covers wire events, state folds independently reconstructed game state.
    static uint Mix(uint h,int v) {return unchecked((h^(uint)v)*16777619u);}
    public void Apply(byte[] buf,int len) {
        var r=new Cursor(buf);
        int next=r.I(),encoded=r.U();
        if(next!=tick+1 || (encoded&32767)!=count) throw new InvalidDataException("Tick or population changed");
        if(encoded!=(512|32768))throw new InvalidDataException("Expected Sunkeep");
        if(tick<0)siege=new SiegeState(count);
        tick++; online=r.U(); active=0;
        uint hash=2166136261;
        for(int i=0;i<count;i++){
            ref Actor a=ref units[i];
            a.lastX=a.x; a.lastZ=a.z;
            a.x=r.S(); a.z=r.S(); a.online=r.B()!=0;
            if(tick==0){a.lastX=a.x;a.lastZ=a.z;}
            if(a.online) active++;
            hash=Mix(Mix(hash,a.x),a.z+(a.online?65536:0));
        }
        int k=r.U();
        if(r.pos+7*k!=len) throw new InvalidDataException("Invalid event payload");
        events+=k;
        sequence=Mix(Mix(sequence,tick),k);
        for(int j=0;j<k;j++) {
            Op op=(Op)r.B();int id=r.U(),target=r.U(),v=r.U();
            sequence=Mix(Mix(Mix(sequence,(int)op),id*2048+target),v);
            CombatMessages.Dispatch(this,op,id,target,v);
        }
        for(int i=0;i<count;i++){
            ref Actor a=ref units[i];
            hash=Mix(Mix(Mix(Mix(hash,a.hp),a.ward),0),a.attack);
        }
        int stage=SiegeState.Stage(tick);
        if(!siege.ramp||siege.deployed!=SiegeState.Strength[stage]||siege.commanders!=SiegeState.Leaders[stage])
            throw new InvalidDataException("Unexpected reinforcement schedule at "+tick);
        hash=Mix(hash,siege.Resolve(units,tick));
        state=Mix(Mix(Mix(Mix(hash,count*10000),0),active),online);
    }
}
public struct Cursor {
    public byte[] data;
    public int pos;
    public Cursor(byte[] b){data=b;pos=0;}
    public int B(){return data[pos++];}
    public int U(){int p=pos;pos+=2;return data[p]|data[p+1]<<8;}
    public int I(){return U()|(U()<<16);}
    public int S(){return (short)U();}
    public void Byte(int b){data[pos++]=(byte)b;}
    public void Short(int s){Byte(s);Byte(s>>8);}
    public void Int(int i){Short(i);Short(i>>16);}
}
public sealed class RaidTape {
    public const int Magic=0x32474D44, Hz=30, Port=42690;
    public int n,seed,steps;
    public Packet[] packets;
    public struct Packet { public long us; public byte[] data; public int len; public uint seq,state; }
    public RaidTape(int count,int seed,int steps) {
        if(count!=512||steps!=120*Hz) throw new InvalidDataException("Bad tape header");
        n=count; this.seed=seed; this.steps=steps; packets=new Packet[steps];
    }
    public static RaidTape Header(BinaryReader br){
        if(br.ReadInt32()!=Magic)throw new InvalidDataException("Unsupported raid recording");
        return new RaidTape(br.ReadInt32(),br.ReadInt32(),br.ReadInt32());
    }
    public static RaidTape Read(string path){
        using(var br=new BinaryReader(File.OpenRead(path))){
            var h=Header(br);
            for(int i=0;i<h.steps;i++){
                ref var p=ref h.packets[i];
                p.us=br.ReadInt64(); p.len=br.ReadInt32();
                if(p.len<10||p.len>262144||p.us<0||i>0&&p.us<h.packets[i-1].us)throw new InvalidDataException("Damaged recording");
                p.data=br.ReadBytes(p.len);p.seq=br.ReadUInt32();p.state=br.ReadUInt32();
            }
            if(br.BaseStream.Position!=br.BaseStream.Length) throw new InvalidDataException("Unexpected trailing bytes");
            return h;
        }
    }
    public void Save(string path){
        using(var w=new BinaryWriter(File.Create(path))){
            w.Write(Magic);w.Write(n);w.Write(seed);w.Write(steps);
            foreach(var p in packets){w.Write(p.us);w.Write(p.len);w.Write(p.data,0,p.len);w.Write(p.seq);w.Write(p.state);}
        }
    }
    public static long Micro(){return (long)(Stopwatch.GetTimestamp()*(1000000.0/Stopwatch.Frequency));}
}
}
