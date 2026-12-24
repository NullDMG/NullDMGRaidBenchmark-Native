using UnityEngine;
using static UnityEngine.Mathf;
namespace NullDMG {
sealed partial class RaidView {
    public Warband band;
    public bool noDraw;
    public BattleForecast forecast;
    public int inspected=119;
    Batch[] cloaks=new Batch[2],standards=new Batch[2],offHand=new Batch[2],gear=new Batch[5];
    Batch crest,contact;
    void Equip(Forge f){
        // Local weapon axes are aligned after the animation pose for a firm grip.
        for(int side=0;side<2;side++){
            int tone=side==0?0x216ED0:0xD73926;
            for(int j=0;j<5;j++){
                float a=(j-2)*.053f;
                f.Box(tone,new Vector3(a,-.121f,-.094f-Abs(a)*.19f),new Vector3(.055f,.339f-Abs(a)*.41f,.015f),0,a*69);
                f.Box(0xF5B657,new Vector3(a,-.274f+Abs(a)*.19f,-.108f-Abs(a)*.19f),new Vector3(.055f,.019f,.015f));
            }
            f.Box(0xFFE4A1,new Vector3(0,-.086f,-.119f),new Vector3(.069f,.069f,.017f),0,45);
            cloaks[side]=Add(f.Finish("Mantle"));
            f.Box(0xE4B761,Vector3.zero,new Vector3(.277f,.351f,.055f));
            f.Box(tone,Vector3.forward*.034f,new Vector3(.233f,.31f,.039f));
            f.Box(0xE6C377,Vector3.forward*.066f,new Vector3(.126f,.126f,.02f),0,45);
            offHand[side]=Add(f.Finish("Aegis"));
            f.Arc(.66f,.733f,360,0,Forge.ColorOf(side==0?0x63CCFF:0xFC5A42,179),18);
            standards[side]=Add(f.Finish("Allegiance"),true);
        }
        f.Arc(0,1,360,0,Forge.ColorOf(0x141424,57),20);contact=Add(f.Finish("Soft contact"),true);
        for(int k=0;k<5;k++){
            f.Box(0x67402E,Vector3.zero,new Vector3(.027f,k>=3?.86f:.194f,.028f));
            if(k<2){
                f.Box(0xCAA159,Vector3.up*.094f,new Vector3(.196f,.03f,.049f));
                f.Box(0xC8DEEC,Vector3.up*.324f,new Vector3(k==0?.052f:.088f,.445f,.034f));
                f.Box(0xFEF3D4,new Vector3(.021f,.325f,.018f),new Vector3(.014f,.445f,.008f));
                f.Box(0xEED18A,Vector3.up*.125f,new Vector3(.079f,.082f,.04f),0,45);
            }else if(k==2){
                for(int q=-1;q<=1;q+=2){
                    f.Box(0xD8974E,new Vector3(0,.16f*q,.077f),new Vector3(.036f,.33f,.039f),0,19*q);
                    f.Box(0xFFE09C,new Vector3(0,.327f*q,.077f),new Vector3(.041f,.074f,.051f));
                }
                f.Box(0xF1DCC1,Vector3.forward*.054f,new Vector3(.009f,.67f,.009f));
            }else{
                int gem=k==3?0xD589ED:0x73F0C5;
                f.Box(0xF9BE57,Vector3.up*.394f,new Vector3(.187f,.031f,.05f));
                f.Box(gem,Vector3.up*.484f,new Vector3(.12f,.12f,.12f),45,45);
            }
            gear[k]=Add(f.Finish("Armament "+k));
        }
        // Small enamel pixel cat badge on the helmet, facing forward.
        f.Insignia(Vector3.forward*.016f,Vector3.left,Vector3.up,.068f,true);
        crest=Add(f.Finish("NullDMG • Enamel"));
    }
    void Attach(int i,int role,int side,float swing,float walk){
        var body=band.people[i];var j=body.joints;
        var q=body.root.rotation;var unit=body.root.localScale;
        gear[role].Add(Matrix4x4.TRS(j[9].position,q*Quaternion.Euler(12+67*swing,0,-11),unit));
        if(role==0)offHand[side].Add(Matrix4x4.TRS(j[6].position+q*Vector3.forward*.165f,q*Quaternion.Euler(2,-27,0),unit));
        if(role<2)crest.Add(j[3].localToWorldMatrix*Move(new Vector3(0,.054f,.067f)));
        if(role<3)cloaks[side].Add(j[1].localToWorldMatrix*Move(new Vector3(0,.094f,-.012f))*Matrix4x4.Rotate(Quaternion.Euler(16+walk*8,0,0)));
    }
}
}
