using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Combines the fixed port miniatures into vertex-coloured meshes.</summary>
internal sealed class HarborMesh {
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> faces = new List<int>();
    public static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    public static Color C(string rgb) { ColorUtility.TryParseHtmlString("#"+rgb,out Color c); return c; }
    void Vertex(Vector3 p, Vector3 n, Color tint) { points.Add(p); normals.Add(n); colors.Add(tint); }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint) {
        Vector3 n=Vector3.Cross(b-a,c-a).normalized; int k=points.Count;
        Vertex(a,n,tint); Vertex(b,n,tint); Vertex(c,n,tint); Vertex(d,n,tint);
        faces.Add(k);faces.Add(k+1);faces.Add(k+2); faces.Add(k);faces.Add(k+2);faces.Add(k+3);
    }
    public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint) {
        Vector3 n=Vector3.Cross(b-a,c-a).normalized;int k=points.Count;
        Vertex(a,n,tint);Vertex(b,n,tint);Vertex(c,n,tint);faces.Add(k);faces.Add(k+1);faces.Add(k+2);
    }
    public void Box(Vector3 c,Vector3 size,Color tint) {BoxRot(c,size,Quaternion.identity,tint);}
    public void BoxRot(Vector3 c,Vector3 size,Quaternion q,Color tint) {
        Vector3 x=q*Vector3.right*size.x*.5f,y=q*Vector3.up*size.y*.5f,z=q*Vector3.forward*size.z*.5f;
        Quad(c-x-y-z,c-x+y-z,c+x+y-z,c+x-y-z,tint);
        Quad(c+x-y+z,c+x+y+z,c-x+y+z,c-x-y+z,tint);
        Quad(c-x+y-z,c-x+y+z,c+x+y+z,c+x+y-z,tint);
        Quad(c-x-y+z,c-x-y-z,c+x-y-z,c+x-y+z,tint);
        Quad(c-x-y+z,c-x+y+z,c-x+y-z,c-x-y-z,tint);
        Quad(c+x-y-z,c+x+y-z,c+x+y+z,c+x-y+z,tint);
    }
    public void Beam(Vector3 a,Vector3 b,float width,Color tint,float depth=0) {
        Vector3 v=b-a;BoxRot((a+b)*.5f,V(width,depth>0?depth:width,v.magnitude),Quaternion.LookRotation(v,Mathf.Abs(v.normalized.y)>.995f?Vector3.forward:Vector3.up),tint);
    }
    public void Cylinder(Vector3 bottom,float radius,float height,Color tint,int sides=12,float topRadius=-1f){
        if(topRadius<0)topRadius=radius;
        for(int j=0;j<sides;j++) {
            float a=j*Mathf.PI*2f/sides,b=(j+1)*Mathf.PI*2f/sides;
            Vector3 x=V(Mathf.Cos(a),0,Mathf.Sin(a)),y=V(Mathf.Cos(b),0,Mathf.Sin(b)),t=bottom+Vector3.up*height;
            Quad(bottom+x*radius,t+x*topRadius,t+y*topRadius,bottom+y*radius,tint);
            Tri(t,t+y*topRadius,t+x*topRadius,tint);
        }
    }
    public GameObject Make(string name,Transform parent,Material mat) {
        GameObject go=new GameObject(name);go.transform.SetParent(parent,false);
        Mesh m=new Mesh {name=name,indexFormat=points.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
        m.SetVertices(points);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(faces,0);m.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh=m;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false; return go;
    }
}
