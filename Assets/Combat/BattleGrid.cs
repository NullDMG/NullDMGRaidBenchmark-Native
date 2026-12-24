using System;
namespace NullDMG {
/// Two metre cells, 8-way A* with corner checks. Cache one route per entity.
/// Centimetre physics coordinates match both network snapshots and the terrain.
public sealed class BattleGrid {
    const int W=81,H=53,N=W*H,Span=96;
    readonly bool[] terrain=new bool[N],occupied=new bool[N];
    readonly int[] path=new int[512*Span],length=new int[512],step=new int[512],last=new int[512],goals=new int[512];
    readonly int[] cost=new int[N],priority=new int[N],from=new int[N],epoch=new int[N],heap=new int[N],place=new int[N];
    int generation,size;
    public int searches,expanded;
    public static readonly int[] Rocks={-2300,1090,186, -1690,-1580,171, 1900,1620,186, 2240,-1100,185, -740,2300,147, 920,-2310,164};
    static int Cell(int x,int z)=>Math.Clamp((z+5300)/200,1,H-2)*W+Math.Clamp((x+8100)/200,1,W-2);
    static int X(int key)=>(key%W-40)*200;
    static int Z(int key)=>(key/W-26)*200;
    public BattleGrid(){
        for(int c=0;c<N;c++){
            int x=Math.Abs(X(c)),z=Math.Abs(Z(c));
            bool blocked=x>7100||z>4400||(x>=3200&&x<=4000&&z>400&&Math.Abs(z-2800)>400);
            for(int r=0;r<Rocks.Length;r+=3){
                int dx=Rocks[r]-X(c),dz=Rocks[r+1]-Z(c),cut=Rocks[r+2]+70;
                if(dx*dx+dz*dz<cut*cut)blocked=true;
            }
            terrain[c]=blocked;
        }
        Array.Copy(terrain,occupied,N);
    }
    public void ResetObstacles(){Array.Copy(terrain,occupied,N);}
    public void Block(int x,int z,int radius){
        int center=Cell(x,z);
        for(int r=-3;r<=3;r++)for(int q=-3;q<=3;q++){
            int key=center+r*W+q,dx=X(key)-x,dz=Z(key)-z;
            if(dx*dx+dz*dz<radius*radius)occupied[key]=true;
        }
    }
    int Nearest(int key) {
        if(!occupied[key])return key;
        int best=key,dist=999;
        for(int r=-4;r<=4;r++)for(int q=-4;q<=4;q++){
            int k=key+r*W+q,d=r*r+q*q;
            if(k>=0&&k<N&&d<dist&&!occupied[k]){best=k;dist=d;}
        }
        return best;
    }
    static int Estimate(int a,int b){
        int dx=Math.Abs(a%W-b%W),dz=Math.Abs(a/W-b/W);
        return 10*Math.Max(dx,dz)+4*Math.Min(dx,dz);
    }
    void Push(int id){
        int k=place[id];if(k<0)k=size++;
        while(k>0){
            int up=(k-1)/2;if(priority[heap[up]]<=priority[id])break;
            heap[k]=heap[up];place[heap[k]]=k;k=up;
        }
        place[id]=k;heap[k]=id;
    }
    int Pop(){
        int first=heap[0],tail=heap[--size],k=0;place[first]=-2;
        if(size==0)return first;
        while(2*k+1<size){
            int child=2*k+1;
            if(child+1<size&&priority[heap[child+1]]<priority[heap[child]])child++;
            if(priority[heap[child]]>=priority[tail])break;
            heap[k]=heap[child];place[heap[k]]=k;k=child;
        }
        heap[k]=tail;place[tail]=k;return first;
    }
    void Search(int id,int origin,int goal){
        searches++;generation++;size=0;length[id]=0;step[id]=-1;
        epoch[origin]=generation;cost[origin]=0;priority[origin]=Estimate(origin,goal);
        place[origin]=-1;Push(origin);
        while(size>0){
            int node=Pop();expanded++;
            if(node==goal){
                int len=0;
                while(node!=origin&&len<Span){path[id*Span+len++]=node;node=from[node];}
                length[id]=len;step[id]=len-1;return;
            }
            for(int dy=-W;dy<=W;dy+=W)for(int dx=-1;dx<=1;dx++){
                int k=node+dy+dx;
                if(occupied[k]||occupied[node+dy]||occupied[node+dx])continue;
                int g=cost[node]+(dx==0||dy==0?10:14);
                if(epoch[k]==generation){if(place[k]==-2||cost[k]<=g)continue;}
                else {epoch[k]=generation;place[k]=-1;}
                cost[k]=g;priority[k]=g+Estimate(k,goal);from[k]=node;Push(k);
            }
        }
    }
    public void Next(int id,int tick,int x,int z,ref int gx,ref int gz){
        int raw=Cell(gx,gz),end=Nearest(raw);
        if(last[id]==0||tick-last[id]>=15||(tick+id)%8==0&&goals[id]!=end){
            int begin=Nearest(Cell(x,z));Search(id,begin,end);
            goals[id]=end;last[id]=tick+1;
        }
        int index=step[id];
        if(index>=0){
            int k=path[id*Span+index];
            int dx=X(k)-x,dz=Z(k)-z;
            if(dx*dx+dz*dz<=82*82){step[id]=--index;if(index>=0)k=path[id*Span+index];}
            if(index>0||index==0&&raw!=end){gx=X(k);gz=Z(k);return;}
        }
        if(raw!=end){gx=X(end);gz=Z(end);}
    }
    public static void Separate(ref int x,ref int z,int cx,int cz,int radius){
        int dx=x-cx,dz=z-cz,d=dx*dx+dz*dz;
        if(d>=radius*radius)return;
        if(d<1){x+=radius;return;}
        int distance=(int)Math.Sqrt(d);
        x=cx+dx*radius/distance;z=cz+dz*radius/distance;
    }
}
}
