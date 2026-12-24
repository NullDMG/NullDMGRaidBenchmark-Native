using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace NullDMG {
// 17 rigid joint frames per rig, 2 influences per vertex. Mesh bind transforms
// are local translations, independent of the Blender editing bone-roll convention.
sealed class Warband {
    public sealed class Skeleton {
        public Transform root;
        public Transform[] joints;
        public SkinnedMeshRenderer skin;
        public Quaternion heading;
        public float stride;
    }
    class Rig {
        public int[] parent;
        public Vector3[] origin;
        public Mesh mesh;
        public Material[] materials;
        static Vector3 Point(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        public Rig(string name,bool giant){
            var asset=Resources.Load<TextAsset>(name);
            if(asset==null)throw new FileNotFoundException("Missing rig "+name);
            using(var b=new BinaryReader(new MemoryStream(asset.bytes))){
                int bones=b.ReadInt32(),verts=b.ReadInt32(),count=b.ReadInt32();
                parent=new int[bones];origin=new Vector3[bones];var bind=new Matrix4x4[bones];
                for(int i=0;i<bones;i++){parent[i]=b.ReadInt32();origin[i]=Point(b);bind[i]=Matrix4x4.Translate(-origin[i]);}
                Vector3[] pos=new Vector3[verts],norm=new Vector3[verts];var uv=new Vector2[verts];
                var weights=new BoneWeight[verts];int[] tri=new int[count];
                for(int i=0;i<verts;i++){
                    pos[i]=Point(b);norm[i]=Point(b);uv[i]=new Vector2(b.ReadSingle(),b.ReadSingle());
                    int a=b.ReadByte(),d=b.ReadByte();float f=b.ReadSingle();
                    weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=d,weight0=f,weight1=1-f};
                }
                for(int i=0;i<count;i++)tri[i]=b.ReadInt32();
                mesh=new Mesh{name=name,vertices=pos,normals=norm,uv=uv,triangles=tri,bindposes=bind,boneWeights=weights};
                mesh.RecalculateBounds();
            }
            materials=new Material[2];
            for(int s=0;s<2;s++){
                var m=new Material(Resources.Load<Shader>("Champion"));
                m.mainTexture=Resources.Load<Texture2D>(name+"-Albedo");
                if(!m.mainTexture)throw new FileNotFoundException("Missing albedo "+name);
                m.SetColor("_Team",s==0?new Color(.14f,.52f,.99f):new Color(.99f,.24f,.085f));
                m.SetFloat("_Giant",giant?1:0);materials[s]=m;
            }
        }
        public Skeleton Create(Transform group,int side,int id,float size,bool visible){
            Transform root=new GameObject(mesh.name+" "+id).transform;root.SetParent(group,false);
            var joints=new Transform[parent.Length];
            for(int i=0;i<parent.Length;i++){
                Transform node=new GameObject("Bone "+i).transform;
                node.SetParent(parent[i]<0?root:joints[parent[i]],false);
                node.localPosition=origin[i]-(parent[i]<0?Vector3.zero:origin[parent[i]]);
                joints[i]=node;
            }
            var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.sharedMaterial=materials[side];skin.bones=joints;skin.rootBone=root;
            skin.quality=SkinQuality.Bone2;skin.localBounds=new Bounds(Vector3.up*.46f,Vector3.one*1.64f);
            skin.lightProbeUsage=LightProbeUsage.Off;skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;
            skin.enabled=visible;
            root.localScale=Vector3.one*size;
            return new Skeleton{root=root,joints=joints,skin=skin,heading=Quaternion.Euler(0,side==0?90:-90,0)};
        }
    }
    public Skeleton[] people=new Skeleton[512],titans=new Skeleton[6];
    readonly bool drawing;
    int lastRoster=-1,lastBossMask=-1;
    public Warband(bool draw){
        drawing=draw;
        var container=new GameObject("Sunkeep • 512 combatants + 6 commanders").transform;
        container.rotation=Quaternion.Euler(0,45,0);
        var knight=new Rig("Vanguard",false);var archer=new Rig("Ranger",false);var priest=new Rig("Oracle",false);
        Rig[] classes={knight,knight,archer,priest,priest};
        for(int i=0;i<512;i++){
            int role=SiegeState.Role(i);
            people[i]=classes[role].Create(container,i/256,i,role<2?2.28f:2.13f,draw);
        }
        Rig[] chiefs={new Rig("Juggernaut",true),new Rig("Overlord",true),new Rig("Hierophant",true)};
        for(int i=0;i<6;i++)titans[i]=chiefs[i%3].Create(container,i/3,i,i%3==1?9.48f:8.16f,draw);
    }
    public void Pose(World w,float alpha,float dt){
        float tick=w.tick+alpha;
        float t=tick/30;
        var s=w.siege;
        if(lastRoster!=s.deployed){
            lastRoster=s.deployed;
            for(int i=0;i<512;i++)people[i].skin.enabled=drawing&&s.InField(i);
        }
        int mask=0;
        for(int i=0;i<6;i++)if(s.BossActive(i))mask|=1<<i;
        if(mask!=lastBossMask){
            lastBossMask=mask;
            for(int i=0;i<6;i++)titans[i].skin.enabled=drawing&&s.BossActive(i);
        }
        for(int i=0;i<512;i++){
            if(!s.InField(i))continue;
            var rig=people[i];ref Actor a=ref w.units[i];ref Actor target=ref w.units[a.target];
            int role=SiegeState.Role(i);
            float x=Lerp(a.lastX,a.x,alpha)*.01f,z=Lerp(a.lastZ,a.z,alpha)*.01f;
            float down=a.hp==0?Clamp01((tick-a.down)/9):Clamp01(1-(tick-a.raised)/10);
            float age=tick-a.attack;
            float speed=Clamp01((Abs(a.x-a.lastX)+Abs(a.z-a.lastZ))*.076f);
            float ax=target.x*.01f-x,az=target.z*.01f-z;
            if(age>22||ax*ax+az*az<.1f){ax=i<256?1:-1;az=0;}
            rig.heading=Quaternion.Slerp(rig.heading,Quaternion.Euler(0,Atan2(ax,az)*Rad2Deg,0),1-Exp(-dt*14));
            rig.stride=Lerp(rig.stride,speed,1-Exp(-dt*11));
            float gait=Sin(t*11.47f+i*2.397f)*rig.stride;
            float swing=age<14?Sin(PI*age/14):0;
            float hit=Clamp01(1-(tick-a.hurt)*.155f);
            var j=rig.joints;
            rig.root.SetLocalPositionAndRotation(new Vector3(x,.11f+.059f*Abs(gait)+.21f*down,z),rig.heading*Quaternion.Euler(-84*down,0,2*hit));
            j[0].localRotation=Quaternion.Euler(2*rig.stride,7*gait,1.5f*gait);
            j[1].localRotation=Quaternion.Euler(6+7*swing-13*hit,-10*gait+22*swing,2*gait);
            j[2].localRotation=Quaternion.Euler(-5-hit*6,0,0);
            j[3].localRotation=Quaternion.Euler(-3,-12*swing+3*gait,0);
            for(int q=0;q<2;q++){
                int arm=q*3+4,leg=q*3+10,sign=q*2-1;
                float walk=gait*sign;
                float raise=role>1?swing*58:(q==1?67*swing:17*swing);
                j[arm].localRotation=Quaternion.Euler(-16-raise-20*walk,-sign*(8+13*swing),-sign*((role>2?64:46)+3*Sin(t*3+i)));
                j[arm+1].localRotation=Quaternion.Euler(-17-raise*.41f,-sign*7,0);
                j[arm+2].localRotation=Quaternion.Euler(7+12*swing,0,2*sign);
                j[leg].localRotation=Quaternion.Euler(30*walk-8-6*swing,0,-sign*1.7f);
                j[leg+1].localRotation=Quaternion.Euler(12+Max(0,-walk)*27+9*swing,0,0);
                j[leg+2].localRotation=Quaternion.Euler(-6-10*walk,0,0);
            }
        }
        for(int i=0;i<6;i++){
            if(!s.BossActive(i))continue;
            var rig=titans[i];int phase=s.lane[i];float wind=tick-s.windup[i],age=tick-s.slam[i];
            float power=wind>=0&&wind<36?SmoothStep(0,1,wind/36):Max(0,1-age/5);
            float hit=Clamp01(1-Abs(age-4)/6);
            var j=rig.joints;float loop=t*1.72f+i;
            rig.root.SetLocalPositionAndRotation(new Vector3(SiegeState.X(i,phase)*.01f,s.hp[i]>0?.14f:-25,SiegeState.Z(i,phase)*.01f),
                Quaternion.Euler(0,(i<3?134:226)+Sin(loop)*9,0));
            j[0].localRotation=Quaternion.Euler(3*Sin(loop),0,0);
            j[1].localRotation=Quaternion.Euler(17*hit-10*power,-14*power,0);
            j[3].localRotation=Quaternion.Euler(6-12*power,Sin(loop)*6,0);
            for(int side=0;side<2;side++){
                int arm=4+3*side;
                j[arm].localRotation=Quaternion.Euler(-11-105*power+Sin(loop+side*3)*11,0,(side*2-1)*(-9+12*power));
                j[arm+1].localRotation=Quaternion.Euler(-8-26*power,0,0);
                j[10+side*3].localRotation=Quaternion.Euler(-10*hit,0,0);
                j[11+side*3].localRotation=Quaternion.Euler(16*hit,0,0);
            }
            j[16].localRotation=Quaternion.Euler(0,Sin(loop)*17,0);
        }
    }
}
}
