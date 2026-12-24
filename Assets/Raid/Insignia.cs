using UnityEngine;
namespace NullDMG {
sealed partial class Forge {
    // Inlaid rectangles traced from Art/nulldmg-mark.svg's 100 x 100 viewBox.
    // Shared geometry for both factions. The border is a narrow thread of gold.
    public void Insignia(Vector3 center,Vector3 right,Vector3 up,float width,bool thread,bool bronze=false){
        var front=Vector3.Cross(up,right).normalized;
        Vector3 At(float x,float y,float layer)=>center+((x-48)*right+(50-y)*up+layer*front)*(.01f*width);
        void Rect(int color,int x,int y,int w,int h,int depth){
            float e=depth==0?2.9f:0;
            Quad(At(x-e,y-e,depth*.39f),At(x+w+e,y-e,depth*.39f),At(x+w+e,y+h+e,depth*.39f),At(x-e,y+h+e,depth*.39f),ColorOf(color));
        }
        int enamel=bronze?0xC89653:0xED5322;
        for(int pass=thread?0:1;pass<=1;pass++){
            int c=pass==0?0xEFC979:enamel;
            Rect(c,28,8,8,8,pass);Rect(c,76,8,8,8,pass);
            Rect(c,28,16,16,8,pass);Rect(c,68,16,16,8,pass);
            Rect(c,28,24,56,12,pass);Rect(c,24,36,68,32,pass);
            Rect(c,4,68,80,8,pass);Rect(c,20,76,52,8,pass);Rect(c,4,84,12,8,pass);
            if(pass==0)Rect(c,32,84,48,8,0);
        }
        int black=bronze?0x3B3632:0x191918;
        Rect(black,32,44,48,8,2);Rect(black,24,52,64,16,2);
        Rect(black,32,68,48,8,2);Rect(black,40,76,32,8,2);Rect(black,32,84,48,8,2);
        Rect(0xFFF9EB,40,52,8,12,3);Rect(0xFFF9EB,64,52,8,12,3);
    }
}
}
