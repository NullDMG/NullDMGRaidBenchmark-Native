using UnityEngine;
using static UnityEngine.Mathf;
namespace NullDMG {
sealed partial class Forge {
    // Ruined battlements bordering an old processional road. Dimensions match BattleGrid.
    public Mesh Valley(){
        var random=new System.Random(239);
        float U()=> (float)random.NextDouble();
        int Pick(int a,int b,int c){int k=random.Next(3);return k==0?a:k==1?b:c;}
        void Rock(int col,float x,float z,float y,float radius,float height,float top,int steps=7,float lean=0){
            float spin=U()*.31f;
            var c=ColorOf(col);
            Vector3 prev=V(x+Sin(spin)*radius,z+Cos(spin)*radius,y);
            Vector3 high=V(x+lean+Sin(spin)*top,z+Cos(spin)*top,y+height);
            for(int k=1;k<=steps;k++){
                float a=spin+2*PI*k/steps;
                var p=V(x+Sin(a)*radius,z+Cos(a)*radius,y);
                var h=V(x+lean+Sin(a)*top,z+Cos(a)*top,y+height);
                Quad(prev,p,h,high,c);if(top>0)Tri(high,h,V(x+lean,z,y+height),c);
                high=h;prev=p;
            }
        }
        void Wall(int c,float x,float z,float y,float w,float h,float d,float rot=0,float tilt=0)=>Box(c,V(x,z,y),new Vector3(w,h,d),rot,tilt);
        void Tuft(float x,float z,float y,float size) {
            for(int i=0;i<5;i++){
                float a=U()*6.28f;
                var baseP=V(x+Sin(a)*.22f,z+Cos(a)*.22f,y);
                var v=V(Cos(a),-Sin(a))*.139f*size;
                Tri(baseP-v,baseP+V(Sin(a)*.46f,Cos(a)*.46f,.36f+U()*.51f)*size,baseP+v,ColorOf(Pick(0x6E843D,0x93A451,0x556C32)));
            }
        }
        void Tree(float x,float z,float y,float h,bool pine){
            Rock(0x4D3A2D,x,z,y,.091f*h,h*.76f,.034f*h,6);
            if(pine)for(int l=0;l<4;l++){
                int c=l==3?0x4C805F:l==2?0x28624D:l==1?0x1B5549:0x143C3B;
                Rock(c,x,z,y+h*(.22f+l*.159f),h*(.306f-l*.049f),h*.43f,.02f,8,U()-.5f);
            }else for(int i=0;i<8;i++){
                float a=i*2.4f,r=U()*.39f*h,w=(.19f+U()*.132f)*h;
                float px=x+r*Sin(a),pz=z+r*Cos(a),e=y+h*(.41f+U()*.405f);
                int col=Pick(0xB65224,0xCA7628,0xE09B39);
                Rock(col,px,pz,e,w*.56f,w*.71f,w,7);
                Rock(col,px,pz,e+w*.69f,w,w*.96f,w*.41f,7);
            }
        }
        void Pennant(float x,float z,float y,int s){
            int team=s<0?0x185BA8:0xAA2428;
            Rock(0x4F3A28,x,z,y,.12f,7.05f,.081f,8);
            Rock(0xE6BC63,x,z,y+7,.22f,.79f,.01f,5);
            Wall(0xEEBD62,x,z,y+6.52f,2.96f,.11f,.112f);
            Wall(team,x,z-.16f,y+4.56f,2.49f,3.86f,.09f);
            Tri(V(x-1.24f,z-.16f,y+2.65f),V(x,z-.16f,y+1.59f),V(x+1.24f,z-.16f,y+2.65f),ColorOf(team));
            foreach(int q in new[]{-1,1})Wall(0xE1B85F,x+q*1.086f,z-.233f,y+4.55f,.056f,3.78f,.023f);
            if(y>1&&y<4){
                Insignia(V(x,z-.25f,y+4.63f),Vector3.right,Vector3.up*1.23f,2.13f,true);
                Insignia(V(x,z-.104f,y+4.63f),Vector3.left,Vector3.up*1.23f,2.13f,true);
            }else{
                Wall(0xE3B963,x,z-.24f,y+4.6f,1.04f,1.04f,.066f,0,45);
                Wall(team,x,z-.29f,y+4.6f,.72f,.72f,.04f,0,45);
                Wall(0xF3D087,x,z-.34f,y+4.6f,.14f,1.4f,.04f);
            }
            for(int k=-1;k<=1;k+=2){
                Wall(0xF6C575,x+.48f*k,z-.234f,y+3.11f,.99f,.060f,.028f,0,k*21);
                Wall(0xE6B159,x+.66f*k,z-.234f,y+6.1f,.73f,.055f,.028f);
            }
            Wall(0xF5C46A,x,z-.236f,y+6.1f,.21f,.21f,.032f,0,45);
        }
        void Pillar(float x,float z,float height,int side,bool flame){
            Rock(0x46424A,x,z,-.34f,2.04f,.72f,1.9f,8);
            Rock(0x897764,x,z,.38f,1.92f,.44f,1.45f,8);
            int n=Max(2,RoundToInt(height/.73f));
            for(int i=0;i<n;i++)Rock(Pick(0x636067,0x766D67,0x706669),x,z,.82f+.73f*i,1.43f,.707f,1.41f,8);
            float y=.82f+.73f*n;
            Rock(0x4A4242,x,z,y,1.43f,.56f,1.96f,8);
            Rock(0xAF8354,x,z,y+.56f,1.91f,.144f,1.91f,8);
            Rock(0x897D72,x,z,y+.7f,1.92f,.37f,1.87f,8);
            if(flame){
                Rock(0x3A3641,x,z,y+1,.71f,.59f,1.18f,8);
                for(int j=-1;j<=1;j++)Rock(side<0?0x54DDFF:0xFF9533,x+j*.37f,z,y+1.48f,.53f,1.69f+U()*.69f,.005f,5,j*.27f);
                Rock(0xFFF6AC,x,z-.4f,y+1.5f,.41f,1.54f,.002f,5);
            }else{
                for(int j=0;j<8;j++)Wall(0x92847A,x+Sin(j*PI/4)*1.57f,z+Cos(j*PI/4)*1.57f,y+1.59f,.74f,1.04f,.58f,j*45);
                Pennant(x,z,y+1,side);
            }
        }
        for(int s=-1;s<=1;s+=2){
            // Two river channels with three wooden crossings each.
            foreach(float x in new[]{0,56}){
                if(x==0&&s==1)continue;
                float l=x==0?-32:s*56-16,r=x==0?32:s*56+16;
                Quad(V(l,-48),V(l,48),V(r,48),V(r,-48),ColorOf(0x847764,100));
            }
            Quad(V(32*s,-50,-1.18f),V(32*s,50,-1.18f),V(40*s,50,-1.18f),V(40*s,-50,-1.18f),ColorOf(0x217DA3,10));
            for(int j=-1;j<=1;j++){
                float z=j*28;
                Wall(0x423839,36*s,z,-.46f,8.5f,.83f,11);
                for(int k=0;k<17;k++)Wall(Pick(0x8D6140,0xAC7951,0x91643F),s*(32.19f+k*.478f),z,.011f,.46f,.085f,10.53f);
                foreach(int q in new[]{-1,1}){
                    Wall(0x43343A,36*s,z+5.46f*q,.72f,8.7f,.32f,.29f);
                    for(int n=0;n<5;n++)Wall(0x5F4335,(32+2*n)*s,z+5.46f*q,.34f,.38f,1.65f,.44f);
                    Pillar(s*41.45f,z+q*7.4f,2.45f,s,true);
                    Pillar(s*30.49f,z+q*7.4f,2+U()*2.38f,s,true);
                }
            }
            for(int i=-49;i<=49;i++){
                float z=i+U();
                if(Abs(z)<5.5f||Abs(Abs(z)-28)<5.5f)continue;
                float x=(32+U()*.7f)*s;
                Rock(Pick(0x474955,0x676265,0x62574F),x,z,-2.1f,.77f+U()*.58f,2.17f+U()*.45f,.59f+U()*.31f,6);
                Rock(0x455057,40*s,z,-2.2f,1,2.51f,.66f,6);
                if(i%3==0)Tuft(x-s,z,0,1.4f);
            }
            for(int j=-2;j<=2;j++){
                int z=j*18;
                Pillar(66*s,z,8+U()*3,s,false);
                if(j==2)continue;
                for(int k=0;k<8;k++)Wall(k%2==0?0x675F60:0x726B64,s*66,z+9,.44f+.91f*k,2.01f,.875f,18.1f);
                for(int k=0;k<10;k++)Wall(0x867867,s*66,z+1+k*1.81f,7.8f,2.15f,1.38f,1.04f);
            }
            // Cast-bronze crests above the two keep entrances.
            Wall(0xB58D54,s*66,0,6.35f,4.32f,4.32f,4.31f,0,45);
            Wall(0x302C31,s*66,0,6.35f,3.93f,3.93f,4.38f,0,45);
            Insignia(V(s*66,-2.22f,6.35f),Vector3.right,Vector3.up,3.49f,false,true);
            for(int i=0;i<375;i++){
                float x=U()*75*s,z=(i%2==0?1:-1)*(37+U()*29);
                float k=Max(0,(Abs(z)-38)*.45f);
                Rock(Pick(0x343844,0x4A4C50,0x515058),x,z,-5,2+U()*3,5+k,1.63f+U()*1.6f,7);
                if(i%3!=0)Tree(x,z,k-.36f,3.7f+U()*9,U()>.19f);
            }
            for(int k=-1;k<=1;k+=2){
                for(int i=0;i<21;i++){
                    float x=s*(25+U()*6),z=k*(10+U()*9.5f);
                    Rock(Pick(0x516039,0x3C5836,0x344E2C),x,z,0,.81f+U(),.27f,.56f);
                    if(i<6)Tree(x,z,0,4.34f+U()*4.75f,i%3!=0);
                }
                for(int i=0;i<26;i++){
                    float x=s*(42+U()*16),z=k*(9+U()*11);
                    Tree(x,z,0,3.66f+U()*8,i%4!=0);
                }
                Pennant(s*25,k*10,0,s);
                for(int i=0;i<25;i++){
                    float x=s*(16+U()*14),z=k*(25+U()*7);
                    if(i<6)Tree(x,z,0,3+U()*6,i%4!=0);
                    Tuft(x,z,0,1.26f);
                }
            }
        }
        int[] rocks=BattleGrid.Rocks;
        for(int j=0;j<rocks.Length;j+=3){
            float x=rocks[j]*.01f,z=rocks[j+1]*.01f,r=rocks[j+2]*.01f;
            Rock(0x4A494B,x,z,-.05f,r+.24f,.37f,r,8);
            Rock(0x8D7967,x,z,.32f,r,.42f,r*.86f,8);
            Rock(0x655D56,x,z,.72f,r*.72f,1.57f,r*.68f,8);
            Rock(0xBD9463,x,z,2.29f,r*.76f,.22f,r*.74f,8);
            Pennant(x,z,2.5f,x<0?-1:1);
            for(int i=0;i<17;i++)Tuft(x+Cos(i*2.41f)*r,z+Sin(i*2.41f)*r,0,1);
        }
        for(int i=0;i<860;i++){
            float a=U()*PI*2,r=14+U()*19;
            float x=Cos(a)*r,z=Sin(a)*r;
            if(Abs(x)>30||Abs(z)<4)continue;
            if(i%3==0)Tuft(x,z,0,U()*.86f+.23f);
            else Rock(Pick(0x787259,0x766D59,0x685E4E),x,z,0,.1f+U()*.28f,.047f+U()*.079f,.09f,5);
        }
        // Inlaid bronze sun compass and split stone rings mark each objective.
        for(int j=-1;j<=1;j++){
            int z=j*28;
            Rock(0x5A5351,0,z,-.18f,8.56f,.203f,8.56f,64);
            Rock(0xB29360,0,z,.024f,8.38f,.011f,8.38f,64);
            Rock(0x625D55,0,z,.036f,8.16f,.011f,8.16f,64);
            Rock(0x796F61,0,z,.05f,6.45f,.013f,6.45f,56);
            Insignia(V(0,z,.103f),Vector3.right,Vector3.forward,2.68f,false,true);
            for(int k=0;k<48;k++){
                float a=2*PI*k/48;
                Wall(Pick(0x847867,0x7B7162,0x908473),7.28f*Sin(a),z+7.28f*Cos(a),.061f,.89f,.028f,1.31f,a*Rad2Deg);
                if(k%3==0){
                    var c=ColorOf(0xC9A86C);
                    Tri(V(1.4f*Sin(a-.35f),z+1.4f*Cos(a-.35f),.086f),V(5.9f*Sin(a),z+5.9f*Cos(a),.086f),V(1.4f*Sin(a+.35f),z+1.4f*Cos(a+.35f),.086f),c);
                }
            }
        }
        return Finish("Frostvale • Sunkeep");
    }
}
}
