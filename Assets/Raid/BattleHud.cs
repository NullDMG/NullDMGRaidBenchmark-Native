using UnityEngine;
using static UnityEngine.Mathf;
namespace NullDMG {
public sealed partial class RaidClient {
    bool showStats;
    float cpuPresent;
    readonly Color gold=Forge.ColorOf(0xEBCC8E),blue=Forge.ColorOf(0x53BDFF),red=Forge.ColorOf(0xFF7650),ebony=Forge.ColorOf(0x111822,225),goldLine=Forge.ColorOf(0xD1AC71,196);
    Texture2D map,markTexture,typeTexture;
    Color32[] mapPixels,baseMap;
    int mapTick=-999;
    static readonly string[] views={"会战","全境","近景","前线"};
    static readonly string[] titles={"铁卫","剑士","游侠","术士","祭司"};
    static readonly string[] zones={"南","中","北"};
    static readonly string[] leaders={"焚岩","狮王","鹿灵"};
    static readonly string[] phases={"先锋行军","先锋接敌","小队增援","狮王入阵","焚岩入阵","鹿灵入阵","全军会合","全面混战"};
    static readonly string[] group={"玄铁","长夜","流萤","霜刃","暮歌","星辰","白鹭","听雪"};
    void Trim(float x,float y,float w,float h){
        Box(x+4,y+3,w-8,h,Forge.ColorOf(0x080D16,75));
        Box(x+3,y,w-6,h,ebony);
        Box(x,y+3,3,h-6,ebony);Box(x+w-3,y+3,3,h-6,ebony);
        Box(x+4,y,w-8,1,goldLine);Box(x+4,y+h-1,w-8,1,Forge.ColorOf(0xAD8655,127));
    }
    void Diamond(float x,float y,float r,Color c){
        var old=GUI.matrix;GUIUtility.RotateAroundPivot(45,new Vector2(x*scale,y*scale));Box(x-r*.5f,y-r*.5f,r,r,c);GUI.matrix=old;
    }
    void Tactical(float x,float y){
        if(map==null){
            map=new Texture2D(160,160,TextureFormat.RGBA32,false);map.filterMode=FilterMode.Bilinear;
            baseMap=new Color32[25600];mapPixels=new Color32[25600];
            for(int k=0;k<25600;k++){
                int px=k%160-80,pz=k/160-80,r=px*px+pz*pz;
                baseMap[k]=r>6300?new Color32():r>6000?Forge.ColorOf(0xD3B27F):r>5540?Forge.ColorOf(0x192129):r>5300?Forge.ColorOf(0x705F4D):
                    Forge.ColorOf(Abs(Abs(px)-46)<5&&Abs(pz)>6&&Abs(Abs(pz)-37)>6?0x146577:Abs(px)<3||Abs(pz)<5||Abs(Abs(pz)-37)<5?0x5B5549:0x253435,234);
            }
        }
        if(Abs(world.tick-mapTick)>=3){
            mapTick=world.tick;System.Array.Copy(baseMap,mapPixels,25600);
            for(int i=0;i<512;i++){
                ref Actor a=ref world.units[i];if(!world.siege.InField(i)||a.hp<=0)continue;
                int j=80+a.x/77,k=80+a.z/77;
                if((j-80)*(j-80)+(k-80)*(k-80)>5100)continue;
                int idx=k*160+j;var c=Forge.ColorOf(i<256?0x61CBFF:0xFF633B);
                mapPixels[idx]=mapPixels[idx+1]=mapPixels[idx+160]=c;
            }
            for(int i=0;i<6;i++){
                if(!world.siege.BossActive(i))continue;
                int v=world.siege.lane[i];
                int ix=80+SiegeState.X(i,v)/77,iz=80+SiegeState.Z(i,v)/77;
                for(int a=-3;a<=3;a++)for(int b=-3;b<=3;b++)if(Abs(a)+Abs(b)<=3)mapPixels[ix+a+(iz+b)*160]=Forge.ColorOf(0xFFE2A1);
            }
            map.SetPixels32(mapPixels);map.Apply(false,false);
        }
        GUI.color=Color.white;GUI.DrawTexture(new Rect(x*scale,y*scale,156*scale,156*scale),map);
        Txt("N",x+66,y-13,24,14,gold,TextAnchor.MiddleCenter,true);
    }
    void BattleHud(float w,float h){
        var s=world.siege;
        float mid=w*.5f,y=h-81;
        Trim(mid-339,17,678,79);
        for(int d=0;d<2;d++){
            float x=d==0?mid-317:mid+102;
            Color c=d==0?blue:red;
            TextAnchor align=d==0?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            Txt(d==0?"苍蓝盟":"赤焰盟",x,22,215,18,c,align,true);
            Txt(s.up[d]+" / "+s.deployed,x,24,215,15,cream,d==0?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
            Box(x,56,215,5,Forge.ColorOf(0x413944));float fill=215*s.up[d]/s.deployed;
            Box(x+(d==0?0:215-fill),56,fill,5,c);
            for(int k=0;k<3;k++){
                int i=d*3+k;
                float bx=x+k*74;
                bool ready=SiegeState.Arrived(i,s.commanders);
                Txt(leaders[k],bx,64,33,12,ready?fog:Forge.ColorOf(0x8F8881));
                if(ready)Box(bx+31,75,35,3,Forge.ColorOf(0x574C48));
                if(ready)Box(bx+31,75,35*s.hp[i]/(float)SiegeState.MaxHP,3,c);
                else Txt("待命",bx+32,64,33,11,Forge.ColorOf(0xB8ADA1));
            }
        }
        Txt(s.deaths[1].ToString(),mid-103,17,71,23,blue,TextAnchor.MiddleCenter,true);
        Txt(s.deaths[0].ToString(),mid+32,17,71,23,red,TextAnchor.MiddleCenter,true);
        Txt("击败",mid-31,23,62,13,gold,TextAnchor.MiddleCenter);
        for(int i=0;i<3;i++){
            int v=s.flags[i];float x=mid+(i-1)*43;
            Diamond(x,70,22,goldLine);Diamond(x,70,19,v>540?Forge.ColorOf(0x175FA1):v<460?Forge.ColorOf(0xA33426):ebony);
            Txt(zones[i],x-13,57,26,13,cream,TextAnchor.MiddleCenter,true);
        }
        Trim(23,17,327,88);
        if(markTexture==null){
            markTexture=Resources.Load<Texture2D>("NullDMG");
            typeTexture=Resources.Load<Texture2D>("Wordmark");
        }
        Box(28,19,88,84,Forge.ColorOf(0x352C28,161));
        GUI.color=Color.white;
        GUI.DrawTexture(new Rect(45*scale,20*scale,54*scale,54*scale),markTexture);
        GUI.DrawTexture(new Rect(32*scale,74*scale,80*scale,23.26f*scale),typeTexture);
        Box(116,26,1,70,goldLine);Diamond(116,60,5,gold);
        Txt("NullDMG",134,22,125,22,gold,TextAnchor.MiddleLeft,true);
        Txt(s.deployed+" × "+s.deployed,248,27,84,14,cream,TextAnchor.MiddleRight);
        int stage=SiegeState.Stage(world.tick);
        string phase=phases[stage];
        Txt(paused?"暂停":warming?"预热":phase,134,59,83,14,cream);
        int sec=world.tick/30;
        int duration=warming?warm:tape.steps/RaidTape.Hz;
        Txt($"{sec/60:00}:{sec%60:00} / {duration/60:00}:{duration%60:00}",212,59,120,14,fog,TextAnchor.MiddleRight);
        Box(134,92,198,2,Forge.ColorOf(0x524634));Box(134,92,198f*(world.tick+1)/(duration*RaidTape.Hz),2,gold);
        if(s.deployed<256&&stage<6){
            int next=SiegeState.StageSeconds[stage+1];
            int nextSize=SiegeState.Strength[stage+1];
            Trim(23,112,327,39);
            Txt(stage==0?"距离首次交锋":"增援后   ·   每方 "+nextSize+" 人",39,117,220,14,gold);
            int left=Mathf.CeilToInt((next*RaidTape.Hz-world.tick)/(float)RaidTape.Hz);
            Txt(left+" 秒",255,117,77,14,cream,TextAnchor.MiddleRight);
        }
        Tactical(w-184,28);
        Trim(23,h-191,248,162);
        Txt("先锋小队",39,h-189,110,15,gold,TextAnchor.MiddleLeft,true);
        if(!locked)Txt("TAB   切换",145,h-187,109,12,fog,TextAnchor.MiddleRight);
        for(int k=0;k<5;k++){
            int i=(view.inspected+3*k)%s.deployed;
            ref Actor a=ref world.units[i];float z=h-156+24*k;
            int role=SiegeState.Role(i);float len=105f*a.hp*.001f;
            Diamond(44,z+9,10,k==0?gold:blue);
            Txt(group[i%8]+" · "+titles[role],56,z-4,100,13,cream);
            Box(149,z+4,105,10,Forge.ColorOf(0x433D41));Box(149,z+4,len,10,Forge.ColorOf(a.hp<290?0xCA5443:0x3289BB));
            Box(149,z+4,len,2,Forge.ColorOf(0xA8DBFF));if(a.ward>0)Box(149,z+16,105f*a.ward/250,2,gold);
        }
        if(!locked){
            Trim(mid-230,y,460,53);
            for(int i=0;i<4;i++){
                float x=mid-219+i*111;
                bool chosen=view.shot==(i==3?4:i);
                if(chosen)Box(x,y+7,104,39,Forge.ColorOf(0x795E39,139));
                Txt((i+1).ToString(),x+10,y+11,21,15,gold,TextAnchor.MiddleCenter,true);
                Txt(views[i],x+33,y+11,58,15,chosen?cream:fog,TextAnchor.MiddleCenter,chosen);
            }
            Box(mid-225,y-29,450,25,Forge.ColorOf(0x111823,167));
            Txt("右键旋转   ·   滚轮缩放   ·   WASD 移动   ·   空格暂停   ·   H 隐藏",mid-223,y-29,446,13,cream,TextAnchor.MiddleCenter);
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        Trim(mid-241,y,482,53);
        Txt(warming?"预热中   /   不计入成绩":"正式采样   /   固定镜头",mid-215,y+8,270,21,gold,TextAnchor.MiddleLeft,true);
        Txt($"剩余 {duration-sec} 秒",mid+55,y+8,160,21,cream,TextAnchor.MiddleRight);
#endif
        float sx=w-268;
        Trim(sx-104,y,349,53);
        bool editor=Application.isEditor;
        Color tint=Forge.ColorOf(editor?0xECCA87:0x80CEFF);
        Box(sx-95,y+8,94,37,Forge.ColorOf(editor?0x4E422D:0x113D62));
        Box(sx-95,y+8,3,37,tint);
        Txt(editor?"Editor":"NATIVE",sx-92,y+12,91,16,tint,TextAnchor.MiddleCenter,true);
        Txt((1000/Max(smooth,.1f)).ToString("F0")+" FPS",sx+15,y+11,102,18,ice,TextAnchor.MiddleLeft,true);
        Txt(smooth.ToString("F2")+(locked?" ms":" ms   ·   F1"),sx+102,y+13,126,14,cream,TextAnchor.MiddleRight);
        if(showStats){
            Trim(sx,y-144,245,137);
            var preview=view.forecast.plans[view.inspected];
            Trim(23,h-243,248,45);
            string shape=preview.shape==0?"圆形":preview.shape==1?"扇形":"直线";
            Txt(preview.target<0?"预判   ·   暂无目标":"预判  "+shape+"   ·   "+preview.affected+" 个目标",39,h-237,205,15,gold);
            Txt("客户端监测     "+variant,sx+14,y-140,214,15,gold,TextAnchor.MiddleLeft,true);
            Txt($"在线    {world.online}    镜头内    {view.visible}",sx+14,y-108,219,14,cream);
            Txt($"事件    {world.events:N0}",sx+14,y-80,219,14,cream);
            Txt($"场景提交    {cpuPresent:F2} ms",sx+14,y-52,219,14,cream);
        }
    }
}
}
