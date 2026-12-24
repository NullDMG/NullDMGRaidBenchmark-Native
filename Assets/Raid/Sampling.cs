using System;
using System.IO;
using UnityEngine;
using Unity.Profiling;

namespace NullDMG {
[Serializable]
sealed class Summary {
    public string mode,variant,unity,device,processor,sequence,state,tape,platform,model,graphicsApi;
    public int targetFps,msaa;
    public int displayStartHz,displayEndHz;
    public double fullBattleFps,fullBattleMeanMs,fullBattleP99Ms;
    public int width,height,seed,players,activeMin=1024,visibleMin=1024,visibleMax,synced,standingMin=1024,steps,events,hits,heals,absorbs,deaths,revives,frames,lateFrames,queuePeak,firstMismatch=-1,pendingAtEnd;
    public long bytes,damage,healing,taken;
    public int teamSize,bossCount,bossSlams,bossKills,bossDamage,skillCasts,effectDispatches,peakParticles,peakFrameEvents,invalidGpuFrames;
    public double drawMeanMs,peakDrawMs,peakDispatchMs,maxSlamFrameMs;
    public bool complete,locked,logicOnly,ramp;
    public int deployedMin=512,deployedMax;
    public string forecastEnd;
    public double decisionsPerFrame,areaTestsPerFrame;
    public int paths,nodes;
    public long previewEvaluations;
    public int warmupFrames;
    public float warmupMaxMs;
    public double p50Ms,p999Ms,frameCvPct,latePct,secondP05Ms,secondP95Ms,secondMinMs,secondMaxMs;
    public double warmupSeconds,seconds,frameMeanMs,p95Ms,p99Ms,maxMs,fps,mainThreadMeanMs,gpuMeanMs,dispatchMeanMs,dispatchP99Ms,delayP99Ms,delayMaxMs,managedBytesPerFrame;
}
sealed class Sampling {
    public Summary s=new Summary();
#if UNITY_ANDROID && !UNITY_EDITOR
    const int Limit=48000;
#else
    const int Limit=512000;
#endif
    readonly float[] frames=new float[Limit],dispatch=new float[Limit],delays=new float[18000];
    readonly FrameTiming[] ft=new FrameTiming[1];
    int startPaths=-1,startNodes;
    void CountWork(BattleForecast forecast){
        s.decisionsPerFrame+=forecast.pairs;s.areaTestsPerFrame+=forecast.areas;
        s.previewEvaluations++;
        if(startPaths<0){startPaths=forecast.grid.searches;startNodes=forecast.grid.expanded;}
        s.paths=forecast.grid.searches-startPaths;
        s.nodes=forecast.grid.expanded-startNodes;
    }
    int cpuCount,gpuCount;
    double sumCPU,sumGPU,sumCode,sumTime;
    int previousEvents,slams;bool afterSlam;
    double squareTime;
    // All buffers are allocated before the sample starts.
    readonly int[] roster=new int[Limit],bosses=new int[Limit],ticks=new int[Limit];
    ProfilerRecorder alloc;
    public void ResetAllocation(){alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);}
    public void Release(){if(alloc.Valid)alloc.Dispose();}
    public void Packet(long us,int length) {
        delays[s.steps++]=Mathf.Max(0,us*.001f);s.bytes+=length+4;
    }
    public void Frame(float ms,float cost,float drawing,int due,World w,RaidView v) {
        if(s.frames>=Limit)throw new InvalidOperationException("Frame sample limit");
        s.peakFrameEvents=Math.Max(s.peakFrameEvents,w.events-previousEvents);previousEvents=w.events;
        s.peakDispatchMs=Math.Max(s.peakDispatchMs,cost);
        s.drawMeanMs+=drawing;s.peakDrawMs=Math.Max(s.peakDrawMs,drawing);
        if(w.siege!=null){
            CountWork(v.forecast);
            int size=w.siege.deployed*2;
            s.deployedMin=Math.Min(s.deployedMin,size);s.deployedMax=Math.Max(s.deployedMax,size);
            roster[s.frames]=size;bosses[s.frames]=w.siege.commanders*2;ticks[s.frames]=w.tick;
            s.peakParticles=Math.Max(s.peakParticles,v.particles);
            if(afterSlam)s.maxSlamFrameMs=Math.Max(s.maxSlamFrameMs,ms);
            afterSlam=w.siege.ultimates>slams;slams=w.siege.ultimates;
        }
        if(alloc.Valid&&alloc.Count>0)s.managedBytesPerFrame+=alloc.LastValue;
        FrameTimingManager.CaptureFrameTimings();
        if(FrameTimingManager.GetLatestTimings(1,ft)>0){
            if(ft[0].cpuMainThreadFrameTime>0){sumCPU+=ft[0].cpuMainThreadFrameTime;cpuCount++;}
            if(ft[0].gpuFrameTime>0&&ft[0].gpuFrameTime<1000){sumGPU+=ft[0].gpuFrameTime;gpuCount++;}
            else if(ft[0].gpuFrameTime>=1000)s.invalidGpuFrames++;
        }
        s.queuePeak=Math.Max(s.queuePeak,due);
        frames[s.frames]=ms;dispatch[s.frames++]=cost;
        sumTime+=ms;sumCode+=cost;squareTime+=ms*ms;
        if(ms>1000.0/60)s.lateFrames++;
        s.visibleMin=Math.Min(s.visibleMin,v.visible);s.visibleMax=Math.Max(s.visibleMax,v.visible);
        s.activeMin=Math.Min(s.activeMin,w.online);s.standingMin=Math.Min(s.standingMin,v.standing);
    }
    static double P(float[] data,int n,float percentile){
        if(n==0)return -1;
        Array.Sort(data,0,n);
        return data[Mathf.CeilToInt(n*percentile)-1];
    }
    void Phases(string name,int n,int steps){
        int[] boundaries=SiegeState.StageSeconds;
        int j=0;
        using(var f=new StreamWriter(name+"-phases.csv")){
            f.WriteLine("start_s,end_s,players,bosses,frames,fps,mean_ms,p50_ms,p95_ms,p99_ms,max_ms,late_pct");
            for(int k=1;k<boundaries.Length;k++){
                int from=j,late=0;
                double sum=0;
                int endTick=k==boundaries.Length-1?steps:Math.Min(steps,boundaries[k]*RaidTape.Hz);
                while(j<n&&ticks[j]<endTick){
                    sum+=frames[j];
                    if(frames[j]>1000.0/60)late++;
                    j++;
                }
                int size=j-from;
                if(size==0)continue;
                float[] data=new float[size];Array.Copy(frames,from,data,0,size);Array.Sort(data);
                float p50=data[Mathf.CeilToInt(size*.50f)-1],p95=data[Mathf.CeilToInt(size*.95f)-1],p99=data[Mathf.CeilToInt(size*.99f)-1];
                if(k==boundaries.Length-1){
                    s.fullBattleFps=1000*size/sum;s.fullBattleMeanMs=sum/size;s.fullBattleP99Ms=p99;
                }
                f.WriteLine(FormattableString.Invariant($"{(double)boundaries[k-1]:F2},{(double)endTick/RaidTape.Hz:F2},{roster[from]},{bosses[from]},{size},{1000*size/sum:F3},{sum/size:F5},{p50:F5},{p95:F5},{p99:F5},{data[size-1]:F5},{100.0*late/size:F5}"));
            }
        }
    }
    void Stability(string name,int n){
        var secondMeans=new float[602];
        int count=0,first=0;double elapsed=0,begin=0;
        using(var f=new StreamWriter(name+"-timeline.csv")){
            f.WriteLine("second,frames,mean_ms,p50_ms,p95_ms,p99_ms,max_ms,over_16ms");
            for(int j=0;j<n;j++){
                elapsed+=frames[j];
                if(elapsed<(count+1)*1000&&j+1<n)continue;
                int numbers=j-first+1;
                float mean=(float)((elapsed-begin)/numbers);
                float[] local=new float[numbers];Array.Copy(frames,first,local,0,numbers);
                Array.Sort(local);int late=0;foreach(float v in local)if(v>1000f/60)late++;
                f.WriteLine(FormattableString.Invariant($"{count+1},{numbers},{mean:F4},{local[(numbers-1)/2]:F4},{local[Mathf.CeilToInt(numbers*.95f)-1]:F4},{local[Mathf.CeilToInt(numbers*.99f)-1]:F4},{local[numbers-1]:F4},{late}"));
                secondMeans[count++]=mean;first=j+1;begin=elapsed;
            }
        }
        s.secondP05Ms=P(secondMeans,count,.05f);s.secondP95Ms=P(secondMeans,count,.95f);
        s.secondMinMs=secondMeans[0];s.secondMaxMs=secondMeans[Math.Max(0,count-1)];
        s.latePct=100.0*s.lateFrames/n;
        s.frameCvPct=100*Math.Sqrt(Math.Max(0,squareTime/n-s.frameMeanMs*s.frameMeanMs))/s.frameMeanMs;
    }
    public void Save(string name,World w,RaidTape tape,bool locked,double warm,double elapsed){
        s.sequence=w.sequence.ToString("X8");s.state=w.state.ToString("X8");
        s.width=Screen.width;s.height=Screen.height;s.seed=tape.seed;s.players=tape.n;s.synced=w.count+1;
        s.events=w.events;s.hits=w.hits;s.deaths=w.deaths;s.revives=w.revives;s.damage=w.damage;s.healing=w.healing;s.absorbs=w.absorbs;s.heals=w.heals;s.taken=w.taken;
        s.platform=Application.platform.ToString();s.model=SystemInfo.deviceModel;
        s.graphicsApi=SystemInfo.graphicsDeviceType.ToString();s.targetFps=Application.targetFrameRate;s.msaa=QualitySettings.antiAliasing;
        s.unity=Application.unityVersion;s.processor=SystemInfo.processorType;s.device=SystemInfo.graphicsDeviceName;
        s.warmupSeconds=warm;s.seconds=elapsed;s.locked=locked;s.complete=s.steps==tape.steps&&s.firstMismatch<0;
        int n=Math.Max(1,s.frames);
        s.drawMeanMs/=n;
        s.decisionsPerFrame/=n;s.areaTestsPerFrame/=n;
        if(w.siege!=null&&w.siege.ramp){s.ramp=true;Phases(name,n,tape.steps);}
        if(w.siege!=null){
            var b=w.siege;s.teamSize=256;s.bossCount=6;s.synced=w.count+6;s.bossSlams=b.ultimates;
            s.bossKills=b.lost[0]+b.lost[1];s.bossDamage=b.bossDamage;s.skillCasts=b.casts;s.effectDispatches=b.dispatched;
        }
        s.frameMeanMs=sumTime/n;s.fps=s.frames/elapsed;s.dispatchMeanMs=sumCode/n;
        s.mainThreadMeanMs=cpuCount==0?-1:sumCPU/cpuCount;s.gpuMeanMs=gpuCount==0?-1:sumGPU/gpuCount;
        s.managedBytesPerFrame=s.managedBytesPerFrame==0?-1:s.managedBytesPerFrame/n;
        Stability(name,n);s.p50Ms=P(frames,s.frames,.5f);s.p999Ms=P(frames,s.frames,.999f);
        s.p95Ms=P(frames,s.frames,.95f);s.p99Ms=P(frames,s.frames,.99f);s.maxMs=frames[n-1];
        s.dispatchP99Ms=P(dispatch,s.frames,.99f);s.delayP99Ms=P(delays,s.steps,.99f);s.delayMaxMs=delays[Math.Max(0,s.steps-1)];
        File.WriteAllText(name+".json",JsonUtility.ToJson(s,true));
        using(var f=new StreamWriter(name+".csv")){
            f.WriteLine("mode,variant,players,steps,events,frames,fps,frame_mean_ms,p95_ms,p99_ms,main_ms,gpu_ms,dispatch_ms,delay_p99_ms,queue_peak,mismatch,pending,sequence,state");
            f.WriteLine(FormattableString.Invariant($"{s.mode},{s.variant},{s.players},{s.steps},{s.events},{s.frames},{s.fps:F3},{s.frameMeanMs:F4},{s.p95Ms:F4},{s.p99Ms:F4},{s.mainThreadMeanMs:F4},{s.gpuMeanMs:F4},{s.dispatchMeanMs:F4},{s.delayP99Ms:F4},{s.queuePeak},{s.firstMismatch},{s.pendingAtEnd},{s.sequence},{s.state}"));
        }
    }
}
}
