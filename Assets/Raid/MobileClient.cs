#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace NullDMG {
public sealed partial class RaidClient {
    string resultsRoot;
    bool mobileRunning;
    AndroidJavaClass displayControl;
    int DisplayHz()=>displayControl.CallStatic<int>("currentHz",UnityEngine.Android.AndroidApplication.currentActivity);
    void RequestHighRefresh(){
        if(displayControl==null)displayControl=new AndroidJavaClass("com.nulldmg.raid.RaidDisplay");
        Application.targetFrameRate=displayControl.CallStatic<int>("request",UnityEngine.Android.AndroidApplication.currentActivity);
    }
    void StartMobile(){
        batch=true;locked=true;
        Application.logMessageReceived+=OnPlayerLog;
        variant="Native";
        QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=4;
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        int w=Mathf.Max(Screen.width,Screen.height),h=Mathf.Min(Screen.width,Screen.height);
        if(h>720)Screen.SetResolution(Mathf.RoundToInt(720f*w/h),720,FullScreenMode.FullScreenWindow);
        RequestHighRefresh();
        resultsRoot=Path.Combine(Application.persistentDataPath,"Benchmarks");
        Directory.CreateDirectory(resultsRoot);
        view=new RaidView(Camera.main);view.Set(0);
        record=snap="";
        path=Path.Combine(Application.temporaryCachePath,"Vanguard.ndmg");
        StartCoroutine(LoadMobile());
    }
    IEnumerator LoadMobile(){
        // StreamingAssets is inside the APK. Only the local jar entry is accessed.
        var request=UnityWebRequest.Get(Application.streamingAssetsPath+"/Vanguard.ndmg");
        request.downloadHandler=new DownloadHandlerFile(path);
        yield return request.SendWebRequest();
        bool ok=request.result==UnityWebRequest.Result.Success;
        string message=request.error;
        request.Dispose();
        if(!ok){Fail("录制读取失败 "+message);yield break;}
        tape=RaidTape.Read(path);
        view.InitializeWar();
        yield return null;
        BeginMobile();
    }
    void BeginMobile(){
        RequestHighRefresh();
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        string run=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
        string dir=Path.Combine(resultsRoot,run);
        Directory.CreateDirectory(dir);
        result=Path.Combine(dir,"run");
        failure=null;ended=false;locked=true;warming=true;warm=20;warmPeak=0;warmFrames=0;
        received=tape.steps;world=null;mobileRunning=true;
        Debug.Log("NullDMG START "+variant+" "+run);
    }
    void OnApplicationPause(bool suspended){
        if(suspended&&mobileRunning&&!ended)Fail("应用进入后台，本轮已中止");
    }
    void FinishMobile(){
        mobileRunning=false;
        Screen.sleepTimeout=SleepTimeout.SystemSetting;
        var s=sample.s;
        if(!s.complete||!s.locked||s.pendingAtEnd!=0||s.fullBattleFps<=0){
            Fail("本轮未通过回放或画面校验");
            return;
        }
        string id=Path.GetFileName(Path.GetDirectoryName(result));
        File.WriteAllText(Path.Combine(resultsRoot,"latest.txt"),id);
        Debug.Log("NullDMG DONE "+variant+" "+id+" "+s.state+" "+s.forecastEnd);
        Application.targetFrameRate=30;
    }
    void ResultInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
        if(!Input.GetMouseButtonUp(0))return;
        Vector3 p=Input.mousePosition;
        float unit=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        float x=(p.x-Screen.width*.5f)/unit,y=(Screen.height*.5f-p.y)/unit;
        if(y<148||y>252||Mathf.Abs(x)>354)return;
        if(x>0||tape==null||view.forecast==null){Application.Quit();return;}
        BeginMobile();
    }
    void DrawMobileResults(float w,float h){
        float x=w*.5f,y=h*.5f;
        var accent=Forge.ColorOf(0x80CEFF);
        Box(0,0,w,h,Forge.ColorOf(0x090F15,151));
        Trim(x-463,y-286,926,572);
        Txt("NullDMG   /   "+variant.ToUpperInvariant(),x-401,y-253,515,32,accent,TextAnchor.MiddleLeft,true);
        if(failure==null){
            var s=sample.s;
            Txt("回放校验通过",x+133,y-248,265,24,ice,TextAnchor.MiddleRight);
            Box(x-400,y-187,800,1,goldLine);
            for(int i=0;i<2;i++){
                float left=x+(i==0?-401:35);
                Txt(i==0?"满载混战  ·  92 秒":"全程  ·  120 秒",left,y-155,373,26,cream);
                double fps=i==0?s.fullBattleFps:s.fps;
                double mean=i==0?s.fullBattleMeanMs:s.frameMeanMs;
                double p99=i==0?s.fullBattleP99Ms:s.p99Ms;
                Txt($"{fps:F2} FPS",left,y-107,395,54,accent,TextAnchor.MiddleLeft,true);
                Txt($"平均 {mean:F2} ms",left,y-19,365,24,cream);
                Txt($"P99   {p99:F2} ms",left,y+26,365,24,cream);
            }
            bool lowRefresh=s.displayStartHz<=60||s.displayEndHz<=60;
            Txt($"{s.width} × {s.height}   /   {s.graphicsApi}   /   目标 {s.targetFps} FPS   /   开始 {s.displayStartHz} Hz   /   结束 {s.displayEndHz} Hz",x-420,y+89,840,19,lowRefresh?gold:fog,TextAnchor.MiddleCenter);
        }else{
            Txt("测试中止",x-400,y-124,800,36,red,TextAnchor.MiddleCenter,true);
            Txt(failure,x-418,y-42,836,21,cream,TextAnchor.MiddleCenter);
        }
        Box(x-340,y+159,324,76,gold);Box(x+16,y+159,324,76,Forge.ColorOf(0x354654));
        Txt(tape==null?"关闭":"重新压测",x-340,y+174,324,28,ebony,TextAnchor.MiddleCenter,true);
        Txt("退出",x+16,y+174,324,28,cream,TextAnchor.MiddleCenter,true);
    }
}
}
#endif
