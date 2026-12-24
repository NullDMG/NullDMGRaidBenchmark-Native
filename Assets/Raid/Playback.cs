using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Sockets;
using UnityEngine;

namespace NullDMG {
public sealed partial class RaidClient {
    static string Arg(string key,string other=""){
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-raid"+key);
        return i<0||i==args.Length-1?other:args[i+1];
    }
    RaidTape tape;
    World world;
    RaidView view;
    Sampling sample;
    int warmFrames;
    float warmPeak;
    long epoch,last,origin,pausedAt;
    volatile int received;
    string failure;
    Task receiver;
    TcpClient client;
    int warm,shotAt,skip,screenX,screenY;
    string path,record,result,snap,variant;
    bool live,locked,warming,ended,hud=true,paused,snapped,batch,over;
    int measuredFrames;
    float smooth=16,peak;
    void Start(){
#if UNITY_ANDROID && !UNITY_EDITOR
        StartMobile();
#else
        result=Arg("Out");
        batch=result!=""||Arg("Quit")=="1";
        Application.logMessageReceived+=OnPlayerLog;
        QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=4;
        Application.targetFrameRate=-1;Application.runInBackground=true;
        view=new RaidView(Camera.main);
        view.noDraw=Arg("Logic")=="1";
        if(view.noDraw)Camera.main.enabled=false;
        view.Set(int.Parse(Arg("View","0")));
        live=Arg("Live")!="";record=Arg("Record");
        locked=batch&&Arg("Shot")=="";
        if(locked)view.Set(0);
        variant=Application.isEditor?"Editor":"Native";
        warm=live?0:int.Parse(Arg("Warm","0"));warming=warm>0;
        snap=Arg("Shot");shotAt=int.Parse(Arg("At","5"));skip=int.Parse(Arg("Skip","0"));
        hud=!view.noDraw&&Arg("Hud","1")!="0";
        path=Arg("Tape",Path.Combine(Application.streamingAssetsPath,"Vanguard.ndmg"));
        if(live) {
            int port=int.Parse(Arg("Live"));
            client=new TcpClient{NoDelay=true,ReceiveTimeout=90000};
            receiver=Task.Factory.StartNew(()=>Receive(port),CancellationToken.None,
                TaskCreationOptions.LongRunning,TaskScheduler.Default);
        } else {
            tape=RaidTape.Read(path);received=tape.steps;
            view.InitializeWar();
        }
#endif
    }
    void Receive(int port){
        using(client){
            client.Connect("127.0.0.1",port);
            var stream=client.GetStream();
            var w=new BinaryWriter(stream);w.Write(RaidTape.Magic);w.Write(-1);
            ReadPackets(new BinaryReader(stream));
        }
    }
    void ReadPackets(BinaryReader r){
        tape=RaidTape.Header(r);
        for(int i=0;i<tape.steps;i++){
            int len=r.ReadInt32();
            if(len<10||len>262144)throw new InvalidDataException("Invalid frame size");
            var data=r.ReadBytes(len);if(data.Length!=len)throw new EndOfStreamException();
            long now=RaidTape.Micro();if(i==0)origin=now;
            tape.packets[i]=new RaidTape.Packet{data=data,len=len,us=now-origin};
            received=i+1;
        }
    }
    void ResetRun(){
        world=new World(tape.n);view.Set(locked?0:view.shot);
        // Never reuse predictions or cached routes from the last frame of warmup.
        if(view.forecast!=null){
            view.forecast=new BattleForecast();
            for(int i=0;i<512;i++){
                var rig=view.band.people[i];
                rig.heading=Quaternion.Euler(0,i<256?90:-90,0);
                rig.stride=0;
            }
            mapTick=-999;
        }
        smooth=16;peak=0;
        sample?.Release();
        sample=batch?new Sampling():null;
        screenX=Screen.width;screenY=Screen.height;
        if(sample!=null){
            sample.s.variant=variant;sample.s.mode=live?"live":"replay";sample.s.tape=live?record:Path.GetFileName(path);
            sample.s.logicOnly=view.noDraw;
            sample.s.warmupMaxMs=warmPeak;sample.s.warmupFrames=warmFrames;
            sample.ResetAllocation();
        }
        epoch=live?origin:RaidTape.Micro()-(locked?0:skip)*1000000L;
        last=epoch;paused=false;over=false;
    }
    void OnDestroy(){
        Application.logMessageReceived-=OnPlayerLog;
#if UNITY_ANDROID && !UNITY_EDITOR
        displayControl?.Dispose();
#endif
        client?.Close();sample?.Release();
    }
    // Unity reports unhandled player exceptions here, outside the frame loop.
    void OnPlayerLog(string message,string trace,LogType type){
        if(type!=LogType.Exception||ended)return;
        Fail(message);
    }
    void Fail(string message){
        failure=message;ended=true;
#if UNITY_ANDROID && !UNITY_EDITOR
        Screen.sleepTimeout=SleepTimeout.SystemSetting;
        Debug.LogError("NullDMG failed: "+message);
#else
        if(batch)Application.Quit(2);
#endif
    }
    System.Collections.IEnumerator SaveFrame(){
        yield return new WaitForEndOfFrame();
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(snap,frame.EncodeToPNG());
        Destroy(frame);
        Debug.Log("Frame saved at tick "+world.tick+" frame "+Time.frameCount+" actual="+Screen.width+"x"+Screen.height);
        ended=true;
        Application.Quit(0);
    }
    void Update(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(ended){ResultInput();return;}
#endif
        if(ended)return;
        Advance();
    }
    void Advance(){
        if(live&&receiver.IsFaulted){
            var error=receiver.Exception.GetBaseException();
            Fail(error.Message);
            Debug.LogException(error);
            return;
        }
        if(received==0)return;
        if(world==null){
            if(!live&&Time.frameCount<6)return;
            ResetRun();
        }
        if(snapped){ if(++measuredFrames>8){ended=true;Application.Quit(5);}return; }
        if(!locked){
            view.Control();
            if(Input.GetKeyDown(KeyCode.F1))showStats=!showStats;
            if(Input.GetKeyDown(KeyCode.Tab))view.inspected=(view.inspected+1)%(world.siege?.deployed??256);
            if(Input.GetMouseButtonDown(0)&&world.siege!=null){
                float factor=Mathf.Min(Screen.width/1600f,Screen.height/900f);
                var m=Input.mousePosition;
                if(m.y>25*factor&&m.y<79*factor){
                    int button=Mathf.FloorToInt(((m.x-Screen.width*.5f)/factor+221)/111);
                    if(button>=0&&button<=3)view.Set(button==3?4:button);
                }
            }
            if(Input.GetKeyDown(KeyCode.H))hud=!hud;
            if(!live&&Input.GetKeyDown(KeyCode.Space)){
                paused=!paused;
                if(paused)pausedAt=RaidTape.Micro();else epoch+=RaidTape.Micro()-pausedAt;
            }
            if(!live&&Input.GetKeyDown(KeyCode.R))ResetRun();
        }else if(Screen.width!=screenX||Screen.height!=screenY||Input.GetKeyDown(KeyCode.F)){
            locked=false;Debug.LogWarning("Sample invalidated by camera or display change");
        }
        if(Input.GetKeyDown(KeyCode.Escape)){Application.Quit(3);return;}
        long now=paused?pausedAt:RaidTape.Micro(),us=now-epoch;
        if(warming&&us>=warm*1000000L){
            warmFrames=sample==null?0:sample.s.frames+1;
            warmPeak=Mathf.Max(warmPeak,(now-last)*.001f);
#if UNITY_ANDROID && !UNITY_EDITOR
            int startHz=DisplayHz();
            Debug.Log($"NullDMG SAMPLE {variant} target={Application.targetFrameRate} display={startHz} Hz");
#endif
            warming=false;ResetRun();now=last;us=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            sample.s.displayStartHz=startHz;
#endif
        }
        int next=world.tick+1,limit=received,due=next;
        while(due<limit&&tape.packets[due].us<=us)due++;
        bool finalBoundary=!over&&us>=tape.steps*1000000L/RaidTape.Hz;
        int end=Math.Min(due,next+120);
        long start=RaidTape.Micro();
        for(int i=next;i<end;i++){
            ref var p=ref tape.packets[i];
            world.Apply(p.data,p.len);
            if(live){p.seq=world.sequence;p.state=world.state;}
            else if(p.seq!=world.sequence||p.state!=world.state){
                if(sample!=null){if(sample.s.firstMismatch<0)sample.s.firstMismatch=i;}
                else throw new InvalidDataException("Divergence at "+i);
            }
            sample?.Packet(RaidTape.Micro()-epoch-p.us,p.len);
        }
        // Include the last tick consumed in the frame crossing the time boundary.
        if(finalBoundary){
            if(sample!=null)sample.s.pendingAtEnd=tape.steps-world.tick-1;
            over=true;
        }
        float cost=(RaidTape.Micro()-start)*.001f;
        float alpha=world.tick<0?0:Mathf.Clamp01((us-tape.packets[world.tick].us)*.00003f);
        if(world.siege!=null){
            if(!world.siege.InField(view.inspected))view.inspected=2;
            if(!locked&&view.shot==0){
                float time=world.tick/(float)RaidTape.Hz;
                // A closer view for the opening march. Captured measurements keep a fixed camera.
                view.zoom=Mathf.SmoothStep(14.4f,24.2f,Mathf.Clamp01((time-5)/9));
            }
        }
        if(world.siege!=null){
            view.InitializeWar();
            view.forecast.Run(world,Mathf.RoundToInt(alpha*256));
            view.band.Pose(world,alpha,paused?0:Mathf.Clamp((now-last)*.000001f,0,.079f));
        }
        long drawStart=RaidTape.Micro();
        view.Draw(world,alpha);
        float drawCost=(RaidTape.Micro()-drawStart)*.001f;
        float ms=(now-last)*.001f;
        if(!paused&&world.siege!=null){
            cpuPresent=Mathf.Lerp(cpuPresent,drawCost,.08f);
        }
        if(ms>0){smooth=Mathf.Lerp(smooth,ms,.063f);peak=Mathf.Max(ms,peak*.988f);}
        if(warming)warmPeak=Mathf.Max(warmPeak,ms);
        if(ms>0&&world.tick>=0)sample?.Frame(ms,cost,drawCost,due-next,world,view);
        last=now;
        if(snap!=""&&us>=shotAt*1000000L&&world.tick>=shotAt*30-3&&Time.frameCount>10){
            StartCoroutine(SaveFrame());snapped=true;return;
        }
        if(world.tick+1==tape.steps&&over) {
            if(live&&record!="")tape.Save(record);
            if(!batch||warming){
                if(live){live=false;record="";}ResetRun();return;
            }
            if(world.siege!=null){
                view.forecast.Run(world,256);
                sample.s.forecastEnd=view.forecast.signature.ToString("X8");
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            sample.s.displayEndHz=DisplayHz();
#endif
            if(result!="")sample.Save(result,world,tape,locked,warm,us/1000000.0);
            ended=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            FinishMobile();
#else
            Application.Quit(sample.s.firstMismatch<0&&locked?0:4);
#endif
        }
    }
}
}
