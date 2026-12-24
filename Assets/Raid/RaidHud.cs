using UnityEngine;

namespace NullDMG {
public sealed partial class RaidClient {
    GUIStyle label;
    Font face;
    float scale;
    static readonly Color cream=Forge.ColorOf(0xFFF5DE),fog=Forge.ColorOf(0xC7BFCA),ice=Forge.ColorOf(0x71E8C4),ink=Forge.ColorOf(0x201B29,240);
    void Box(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x*scale,y*scale,w*scale,h*scale),Texture2D.whiteTexture);
    }
    void Panel(float x,float y,float w,float h){
        Box(x+4,y+5,w-8,h,Forge.ColorOf(0x1F1327,60));
        Box(x+4,y,w-8,h,ink);Box(x,y+4,4,h-8,ink);Box(x+w-4,y+4,4,h-8,ink);
    }
    void Txt(string text,float x,float y,float width,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false){
        label.fontSize=Mathf.RoundToInt(size*scale);label.normal.textColor=c;label.alignment=anchor;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        GUI.color=Color.white;GUI.Label(new Rect(x*scale,y*scale,width*scale,(size+13)*scale),text,label);
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint||!hud)return;
#if !UNITY_ANDROID || UNITY_EDITOR
        if(ended&&failure==null)return;
#endif
        scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        float width=Screen.width/scale,height=Screen.height/scale,mid=width*.5f;
        if(label==null){
#if UNITY_ANDROID && !UNITY_EDITOR
            face=Font.CreateDynamicFontFromOSFont(new[]{"Noto Sans CJK SC","Noto Sans CJK JP","Droid Sans Fallback","Roboto"},26);
#else
            face=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},22);
#endif
            label=new GUIStyle(GUI.skin.label){font=face,padding=new RectOffset(),wordWrap=false};
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        if(ended){DrawMobileResults(width,height);GUI.color=Color.white;return;}
#endif
        if(world!=null&&world.siege!=null&&failure==null){BattleHud(width,height);GUI.color=Color.white;return;}
        Panel(mid-320,height*.5f-29,640,58);
        Txt(failure??"正在集结先锋…",mid-303,height*.5f-16,606,18,cream,TextAnchor.MiddleCenter);
        GUI.color=Color.white;
    }
}
}
