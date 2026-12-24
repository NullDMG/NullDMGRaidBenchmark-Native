using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace NullDMG {
sealed partial class Forge {
    public static Color32 ColorOf(int c,int a=255)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)a);
    readonly List<Vector3> pos=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    public void Tri(Vector3 a,Vector3 b,Vector3 c,Color32 col) {
        pos.Add(a);pos.Add(b);pos.Add(c);colors.Add(col);colors.Add(col);colors.Add(col);
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col){
        Tri(a,b,c,col);Tri(c,d,a,col);
    }
    public Mesh Finish(string name) {
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(pos);mesh.SetColors(colors);int[] t=new int[pos.Count];for(int j=0;j<t.Length;j++)t[j]=j;
        mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.UploadMeshData(true);
        pos.Clear();colors.Clear();return mesh;
    }
    public void Box(int c,Vector3 center,Vector3 s,float yaw=0,float roll=0) {
        var q=Quaternion.Euler(0,yaw,roll);
        Vector3 x=q*Vector3.right*s.x*.5f,y=q*Vector3.up*s.y*.5f,z=q*Vector3.forward*s.z*.5f;
        Vector3 a=center-x-y-z,b=a+2*x,d=a+2*z,e=d+2*x; y*=2;
        var col=ColorOf(c);
        Quad(a,b,e,d,col);Quad(a+y,d+y,e+y,b+y,col);
        Quad(a,a+y,b+y,b,col);Quad(b,b+y,e+y,e,col);
        Quad(e,e+y,d+y,d,col);Quad(d,d+y,a+y,a,col);
    }
    public void Arc(float r,float outer,float angle,float y,Color32 col,int pieces=100) {
        for(int j=0;j<pieces;j++){
            float a=angle*(j/(float)pieces-.5f)*Deg2Rad,b=a+angle*Deg2Rad/pieces;
            Vector3 p=new Vector3(Sin(a),0,Cos(a)),q=new Vector3(Sin(b),0,Cos(b)),u=Vector3.up*y;
            Quad(u+p*r,u+p*outer,u+q*outer,u+q*r,col);
        }
    }
    static Vector3 V(float x,float z,float y=0)=>new Vector3(x,y,z);
}
}
