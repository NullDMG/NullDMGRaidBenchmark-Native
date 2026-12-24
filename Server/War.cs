using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json;
using NullDMG;
partial class Program {
    static int Roster(int tick)=>SiegeState.Strength[SiegeState.Stage(tick)];
    static int Arrival(int b)=>SiegeState.StageSeconds[b%3==1?3:b%3==0?4:5];
    static int CentreOut(int squad)=>squad%2==0?7-squad/2:8+squad/2;
    static void Entry(int i,out int x,out int z){
        int id=i&255,rank=id%16,squad=id/16;
        int bank=squad==0?18:40+(squad%4)*2;
        int lane=squad<4?0:squad%2==0?-28:28;
        x=(i<256?-1:1)*(bank*100+(rank%4)*124);
        z=lane*100+(rank/4)*160-240;
        if(squad>=4)z+=squad%4<2?76:-76;
    }
    static int WarRole(int id)=>((id%256)%16)*5/16;
    // Four 16-player companies per battalion. Both factions use mirrored deployment.
    static void WarMarch(int id,double time,out short x,out short z){
        int local=id%256,team=id<256?-1:1;
        int rank=local%16,squad=CentreOut(local/16);
        double phase=time*.69+squad*1.62+id*.047;
        double depth=rank*1.62-5.6+3.4*Math.Sin(phase)+1.6*Math.Sin(time*1.45+rank);
        double column=(squad-7.5)*2.84+team*.68+3.1*Math.Cos(phase+time*.39)+1.65*Math.Sin(time*1.1+id);
        depth+=2.3*Math.Sin(id*5.1+time*.53);
        x=(short)(team*100*depth);z=(short)(100*column);
    }
    static void Siege(Peer[] peers,TcpClient[] clients,NetworkStream output,string report){
        var battle=new Battle(peers,seed);int total=Hz*seconds;
        byte[] frame=new byte[262144];
        int slow=0,min=n,peak=0,groups=0;long bytes=0,events=0;
        double late=0,work=0;
        var clock=Stopwatch.StartNew();
        for(int t=0;t<total;t++){
            double due=t*1000.0/Hz;
            while(clock.Elapsed.TotalMilliseconds<due){if(due-clock.Elapsed.TotalMilliseconds>1.5)Thread.Sleep(1);else Thread.SpinWait(40);}
            double start=clock.Elapsed.TotalMilliseconds;late=Math.Max(late,start-due);
            int len=battle.Tick(t,frame);
            min=Math.Min(min,battle.active);bytes+=len;events+=battle.events;peak=Math.Max(peak,battle.events);
            output.Write(frame,0,len);groups++;
            if(t>0&&t<total-3)for(int i=t%3;i<n;i+=3)peers[i].Feedback(t,battle.focus[i]);
            double dt=clock.Elapsed.TotalMilliseconds-start;work=Math.Max(work,dt);if(dt>1000.0/Hz)slow++;
        }
        foreach(var c in clients)c.Dispose();
        string json=JsonSerializer.Serialize(new{scene="Sunkeep",profile="ramp",bots=n,perFaction=256,observers=1,minActive=min,steps=total,seed,seconds,bytes,sumEvents=events,peakEvents=peak,writes=groups,commands=peers.Sum(a=>a.commands),minInputs=peers.Min(a=>a.commands),overBudget=slow,maxWorkMs=work,maxLateMs=late,elapsed=clock.Elapsed.TotalSeconds},new JsonSerializerOptions{WriteIndented=true});
        File.WriteAllText(report,json);Console.WriteLine(json);
    }
    sealed class Battle {
        readonly Peer[] p;
        readonly int[] x=new int[512],z=new int[512],cells=new int[32*24],next=new int[512],flags={500,500,500},caster=new int[512];
        public int[] focus=new int[512];
        public int active,events;
        Cursor w;int tick;
        readonly Random random;
        public Battle(Peer[] peers,int seed){
            p=peers;random=new Random(seed);
            for(int i=0;i<512;i++){
                x[i]=p[i].x;z[i]=p[i].z;focus[i]=i^256;
                Entry(i,out x[i],out z[i]);
            }
        }
        void Send(Op op,int id,int target,int value){w.Byte((int)op);w.Short(id);w.Short(target);w.Short(value);events++;}
        int Key(int i)=>((z[i]+7200)/600)*32+(x[i]+9600)/600;
        int D2(int i,int j){int dx=x[i]-x[j],dz=z[i]-z[j];return dx*dx+dz*dz;}
        readonly int[] hp=Enumerable.Repeat(SiegeState.MaxHP,6).ToArray(),wake=new int[6],warnings=Enumerable.Repeat(-999,6).ToArray(),aim=new int[6];
        int deployed=256,commanders=3;
        readonly int[] phases=new int[6];
        bool Field(int i)=>(i&255)<deployed;
        bool Present(int boss)=>SiegeState.Arrived(boss,commanders);
        void BossSystem(){
            for(int b=0;b<6;b++){
                if(!Present(b))continue;
                int slot=b%3,team=b/3;
                if(hp[b]<=0&&tick>=wake[b])hp[b]=SiegeState.MaxHP;
                bool prepare=(tick+b*23)%138==0;
                if(hp[b]>0&&prepare&&phases[b]>=1000){
                    warnings[b]=tick;aim[b]=(team==0?90:270)+(slot==0?-34:slot==2?34:0);
                    Send(Op.Windup,b,0,aim[b]);
                }
                if(hp[b]>0&&tick-warnings[b]==36){
                    Send(Op.Slam,b,0,slot);
                    int cx=SiegeState.X(b,phases[b]),cz=SiegeState.Z(b,phases[b]);
                    for(int j=0;j<512;j++){
                        var a=p[j];bool ally=j/256==team;
                        if(!Field(j)||a.hp==0||ally!=(slot==2))continue;
                        int dx=x[j]-cx,dz=z[j]-cz;
                        int range=slot==1?2950:slot==2?2600:3250;
                        if(dx*dx+dz*dz>range*range)continue;
                        if(slot==0&&(dx*Math.Sin(aim[b]*Math.PI/180)+dz*Math.Cos(aim[b]*Math.PI/180))<.65*Math.Sqrt(dx*dx+dz*dz))continue;
                        if(slot==2){
                            int heal=Math.Min(1000-a.hp,128);a.hp+=heal;
                            Send(Op.Restore,team*256+15,j,heal);a.ward=185;a.expire=tick+65;Send(Op.Ward,j,0,a.ward);
                        }else {
                            int v=(slot==0?219:143)+random.Next(0,31);
                            int absorb=Math.Min(a.ward,v);if(absorb>0){v-=absorb;a.ward-=absorb;Send(Op.Absorb,j,0,absorb);}
                            v=Math.Min(a.hp,v);a.hp-=v;Send(Op.Harm,j,0,v);
                            if(a.hp==0){a.up=tick+60+j%42;a.ward=0;Send(Op.Down,j,b,0);}
                        }
                    }
                }
                Send(Op.Titan,b,phases[b],hp[b]);
            }
        }
        readonly BattleGrid grid=new BattleGrid();
        void Movement(){
            Array.Clear(cells);active=0;
            grid.ResetObstacles();
            for(int b=0;b<6;b++)if(Present(b)&&hp[b]>0)grid.Block(SiegeState.X(b,phases[b]),SiegeState.Z(b,phases[b]),332);
            for(int i=0;i<512;i++){
                var a=p[i];a.Receive(tick);bool live=tick-a.stamp<30;if(live)active++;
                if(Field(i)&&a.hp>0){
                    int destZ=a.z,destX=a.x;
                    grid.Next(i,tick,x[i],z[i],ref destX,ref destZ);
                    x[i]+=Math.Clamp(destX-x[i],-24,24);
                    z[i]+=Math.Clamp(destZ-z[i],-24,24);
                    var rocks=BattleGrid.Rocks;
                    for(int r=0;r<rocks.Length;r+=3)BattleGrid.Separate(ref x[i],ref z[i],rocks[r],rocks[r+1],rocks[r+2]+53);
                    for(int j=0;j<i;j++)if(Field(j)&&p[j].hp>0)BattleGrid.Separate(ref x[i],ref z[i],x[j],z[j],101);
                    for(int b=0;b<6;b++){
                        if(!Present(b)||hp[b]<=0)continue;
                        BattleGrid.Separate(ref x[i],ref z[i],SiegeState.X(b,phases[b]),SiegeState.Z(b,phases[b]),310);
                    }
                    int cell=Key(i);next[i]=cells[cell];cells[cell]=i+1;
                }
                w.Short(x[i]);w.Short(z[i]);w.Byte(live?1:0);
            }
        }
        int Target(int i,bool support){
            int best=-1,score=int.MaxValue;
            // Requests are hints. The server rejects stale, dead and out-of-range targets.
            int wish=p[i].target;
            for(int j=support?i&256:256-(i&256),end=j+256;j<end;j++){
                if(!Field(j)||p[j].hp<=0)continue;
                int d=D2(i,j);
                int s=support?d+p[j].hp*10000:d;
                if(wish==j)s-=250000;
                if(s<score){score=s;best=j;}
            }
            if(best<0)return -1;
            focus[i]=best;return best;
        }
        void Cast(int i,int role){
            bool aid=role==4;
            bool ultimate=(tick/20+i*7)%6==0;
            int target=Target(i,aid);if(target<0){p[i].cd=tick+6;return;}
            int reach=ultimate?5200:role<2?1150:role==2?3300:4200;
            if(D2(i,target)>reach*reach){p[i].cd=tick+3+(i%3);return;}
            int r=ultimate?1150:role<2?340:role==2?475:650;
            int limit=ultimate?27:role<2?5:role==2?8:14;
            int value=ultimate?9:role<2?23:role==2?17:15;
            var a=p[i];
            a.cd=tick+18+random.Next(0,6);
            Send(Op.Cast,i,target,role+(ultimate?8:0));
            int boss=(i<256?3:0)+(z[i]<-700?0:z[i]>700?2:1);
            int dx=x[i]-SiegeState.X(boss,phases[boss]),dz=z[i]-SiegeState.Z(boss,phases[boss]);
            if(!aid&&Present(boss)&&hp[boss]>0&&dx*dx+dz*dz<2500*2500&&(i+tick)%3==0){
                int v=Math.Min(hp[boss],ultimate?92:43);hp[boss]-=v;Send(Op.SiegeHit,i,boss,v);
                if(hp[boss]==0)wake[boss]=tick+220;
            }
            if(role==0){a.ward=ultimate?220:115;a.expire=tick+26;Send(Op.Ward,i,0,a.ward);}
            int cell=Key(target),rad=(r+599)/600;
            // Resolve primary hit first, then neighbours from the target's spatial cells.
            Strike(i,target,aid,value,ultimate);
            for(int row=-rad;row<=rad;row++)for(int col=-rad;col<=rad;col++){
                int h=cell+row*32+col;if(h<0||h>=cells.Length)continue;
                for(int j=cells[h]-1;j>=0;j=next[j]-1){
                    if(j==target||p[j].hp<=0||(j&256)!=(target&256)||D2(target,j)>r*r)continue;
                    Strike(i,j,aid,value,ultimate);if(--limit==1)return;
                }
            }
        }
        void Strike(int i,int j,bool aid,int power,bool ultimate){
            var a=p[j];int v=power+random.Next(0,6);
            if(aid){
                v=Math.Min(1000-a.hp,v*2);a.hp+=v;Send(Op.Restore,i,j,v);
                if(ultimate&&a.ward==0){a.ward=75;a.expire=tick+32;Send(Op.Ward,j,0,a.ward);}
            }else{
                if(a.ward>0){int b=Math.Min(a.ward,v);a.ward-=b;v-=b;Send(Op.Absorb,j,0,b);}
                v=Math.Min(a.hp,v);a.hp-=v;Send(Op.Impact,i,j,v);
                if(a.hp==0){a.up=tick+57+j%35;a.ward=0;Send(Op.Down,j,i,0);}
            }
        }
        public int Tick(int t,byte[] data){
            tick=t;double phase=(double)t/Hz;
            int prev=deployed;
            deployed=Roster(t);
            commanders=SiegeState.Leaders[SiegeState.Stage(t)];
            for(int b=0;b<6;b++)phases[b]=(int)(1000*Math.Clamp((phase-Arrival(b))/7,0,1));
            events=0;w=new Cursor(data){pos=4};w.Int(t);w.Short(512|32768);w.Short(0);Movement();w.Short(0);
            if(t==0)Send(Op.Profile,0,0,2);
            if(prev!=deployed||t==0)Send(Op.Deploy,0,commanders,deployed);
            for(int i=0;i<512;i++){
                var a=p[i];
                if(!Field(i)){caster[i]=0;continue;}
                if(a.hp==0&&a.up<=t){
                    a.hp=1000;a.ward=250;a.expire=t+120;x[i]=(i<256?-1:1)*2530;
                    Send(Op.Raise,i,0,a.hp);Send(Op.Ward,i,0,a.ward);
                }
                if(a.ward>0&&t>=a.expire){a.ward=0;Send(Op.Expire,i,0,1);}
                if(phase>=6&&a.hp>0&&t-a.stamp<30&&a.action==WarRole(i)+1&&a.cd<=t)caster[i]=1;
                else caster[i]=0;
            }
            // Alternate faction initiative and rotate squad order on each server step.
            for(int k=0;k<n;k++){
                int i=((k/2+t*17)%256)+((k+t)%2)*256;
                if(caster[i]!=0&&p[i].hp>0)Cast(i,WarRole(i));
            }
            BossSystem();
            if(t%6==0)for(int lane=0;lane<3;lane++){
                int balance=0;
                for(int i=0;i<512;i++)if(Field(i)&&p[i].hp>0&&Math.Abs(x[i])<970&&Math.Abs(z[i]-(lane-1)*2800)<880)balance+=i<256?1:-1;
                flags[lane]=Math.Clamp(flags[lane]+Math.Clamp(balance,-21,21),0,1000);
                Send(Op.Capture,lane,0,flags[lane]);
            }
            if(events>=35000)throw new InvalidDataException("Frame too large");
            int len=w.pos;w.pos=0;w.Int(len-4);w.pos=10;w.Short(active);w.pos=12+512*5;w.Short(events);return len;
        }
    }
}
