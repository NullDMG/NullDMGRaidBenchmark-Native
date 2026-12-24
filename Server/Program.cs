using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Text.Json;
using NullDMG;

partial class Program {
    const int Hz=RaidTape.Hz;
    static int n,seconds,seed,port;
    static async Task Main(string[] args) {
        string Arg(string k,string d){int i=Array.IndexOf(args,"--"+k);return i<0?d:args[i+1];}
        n=512;seconds=120;seed=int.Parse(Arg("seed","61987"));port=int.Parse(Arg("port",RaidTape.Port.ToString()));
        if(args.Length%2!=1)throw new ArgumentException("Expected option-value pairs");
        for(int i=1;i<args.Length;i+=2)if(args[i]!="--file"&&args[i]!="--port"&&args[i]!="--seed"&&args[i]!="--report")
            throw new ArgumentException("Unknown option "+args[i]);
        switch(args[0]){
            case "server":await Server(Arg("report","server.json"));break;
            case "bots":await Task.WhenAll(Enumerable.Range(0,n).Select(Bot));break;
            case "record":await Record(Arg("file","raid.ndmg"));break;
            case "verify":Verify(Arg("file","raid.ndmg"));break;
            default:throw new ArgumentException("server | bots | record | verify");
        }
    }
    static async Task<TcpClient> Connect(int id){
        var c=new TcpClient{NoDelay=true};
        await c.ConnectAsync(IPAddress.Loopback,port);
        byte[] intro=new byte[8];var w=new Cursor(intro);w.Int(RaidTape.Magic);w.Int(id);await c.GetStream().WriteAsync(intro);
        return c;
    }
    // Each socket receives an individual health/target update, then sends a new move + skill request.
    static async Task Bot(int id){
        using var c=await Connect(id);var socket=c.GetStream();
        byte[] b=new byte[16];
        while(await socket.ReadAsync(b.AsMemory(0,1))!=0){
            await socket.ReadExactlyAsync(b.AsMemory(1,15));
            var r=new Cursor(b);int tick=r.I(),hp=r.U(),weak=r.U(),localN=r.U(),total=r.I(),ward=r.U();
            if(n!=localN)throw new InvalidDataException("Bot count mismatch");
            WarMarch(id,(double)tick/Hz,out var x,out var z);
            int skill=hp==0||tick<6*Hz||(id&255)>=Roster(tick)?0:WarRole(id)+1;
            var w=new Cursor(b);w.Int(tick);w.Short(x);w.Short(z);w.Short(weak);w.Short(skill);
            await socket.WriteAsync(b.AsMemory(0,12));
        }
    }
    class Peer {
        public NetworkStream socket;
        public int x,z,hp=1000,ward,expire,up,cd,commands,stamp=-1;
        public byte[] send=new byte[16],recv=new byte[12];
        public int action,target;
        public Peer(TcpClient c){socket=c.GetStream();}
        public void Feedback(int tick,int low){
            var w=new Cursor(send);w.Int(tick);w.Short(hp);w.Short(low);w.Short(n);w.Int(seconds*Hz);w.Short(ward);socket.Write(send);
        }
        public void Receive(int tick){
            if(socket.Socket.Available<12)return;
            socket.ReadExactly(recv);var r=new Cursor(recv);int at=r.I(),xx=r.S(),zz=r.S(),who=r.U(),skill=r.U();
            if(at<=stamp||at>tick||Math.Abs(xx)>7600||Math.Abs(zz)>4800||who>n||skill>5)throw new InvalidDataException();
            stamp=at;x=xx;z=zz;action=skill;target=who;commands++;
        }
    }
    static async Task Server(string report) {
        int total=Hz*seconds;
        var listen=new TcpListener(IPAddress.Loopback,port);listen.Start(2048);
        Console.WriteLine($"Listening on loopback {port} for {n} bots + 1 observer");
        var clients=new TcpClient[n+1];var p=new Peer[n];
        for(int i=0;i<=n;i++){
            var client=await listen.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(90));client.NoDelay=true;
            client.SendTimeout=5000;client.ReceiveTimeout=5000;
            var reader=new BinaryReader(client.GetStream());
            if(reader.ReadInt32()!=RaidTape.Magic)throw new InvalidDataException();
            int id=reader.ReadInt32();if(id==-1)id=n;
            if(id<0||id>n||clients[id]!=null)throw new InvalidDataException("Unexpected bot id");
            clients[id]=client;
            if(id<n)p[id]=new Peer(client);
        }
        listen.Stop();var output=clients[n].GetStream();
        var rand=new Random(seed);
        for(int i=0;i<n;i++){p[i].Feedback(0,i);p[i].cd=rand.Next(0,19);}
        long begin=Environment.TickCount64;
        while(p.Any(a=>a.stamp<0)){
            foreach(var a in p)if(a.stamp<0)a.Receive(0);
            if(Environment.TickCount64-begin>10000)throw new IOException("Initial input missing");
            Thread.Sleep(1);
        }
        var header=new BinaryWriter(output);header.Write(RaidTape.Magic);header.Write(n);header.Write(seed);header.Write(total);
        Siege(p,clients,output,report);
    }
    static async Task Record(string path) {
        using var socket=await Connect(-1);using var br=new BinaryReader(socket.GetStream());
        var h=RaidTape.Header(br);var world=new World(h.n);long start=0;
        for(int i=0;i<h.steps;i++){
            int len=br.ReadInt32();var data=br.ReadBytes(len);long at=RaidTape.Micro();if(i==0)start=at;
            world.Apply(data,len);
            h.packets[i]=new RaidTape.Packet{data=data,len=len,us=at-start,seq=world.sequence,state=world.state};
        }
        h.Save(path);Verify(path);
    }
    static void Verify(string path){
        var h=RaidTape.Read(path);var w=new World(h.n);
        foreach(var p in h.packets){
            w.Apply(p.data,p.len);
            if(p.seq!=w.sequence||p.state!=w.state)throw new Exception($"Diverged at tick {w.tick}");
        }
        Console.WriteLine($"OK {h.n} bots, {h.steps} ticks, {w.events} events, {w.damage} damage, {w.healing} healing, {w.deaths} deaths, {w.revives} revives, {w.sequence:X8}/{w.state:X8}");
    }
}
