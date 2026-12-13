using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Samples visible miniature surfaces at the moment the operator marks the tape.</summary>
internal sealed class RangeSurvey {
    struct Sample {public int a,b,c;public float u,v;}
    sealed class Body {
        public Transform frame; public SkinnedMeshRenderer rig;
        public Transform[] bones;public Matrix4x4[] bind,palette;public BoneWeight[] weights;public Vector3[] rest,posed;
        public Vector3[] local;public Sample[] samples;
    }
    readonly List<Body> bodies=new List<Body>();
    readonly System.Random random=new System.Random(198617);
    readonly Vector3[] hit=new Vector3[GridW*GridH];
    readonly float[] depth=new float[GridW*GridH];
    readonly int[] pixel=new int[GridW*GridH];
    const int GridW=127,GridH=73,MaximumReturns=4400;
    readonly Camera camera;
    readonly List<byte> buffer=new List<byte>(MaximumReturns*8);
    static int CountFor(string name){
        if(name.Contains("Industrial coast"))return 7500;
        if(name.Contains("No. 3 crane"))return 1200;
        if(name.Contains("passenger ferry"))return 2800;
        if(name.Contains("refinery")||name.Contains("fishing quarter"))return 1350;
        if(name.Contains("flag"))return 65;
        if(name.Contains("Black-tailed"))return 20;
        if(name.Contains("witness"))return 12;
        if(name.Contains("radar")||name.Contains("fishing gear"))return 90;
        return 0;
    }
    public RangeSurvey(HarborWorld world){
        camera=world.camera;
        foreach(var f in world.root.GetComponentsInChildren<MeshFilter>(true)){
            int n=CountFor(f.gameObject.name);if(n==0||f.sharedMesh==null)continue;
            var body=new Body{frame=f.transform};var v=f.sharedMesh.vertices;var s=SampleMesh(v,f.sharedMesh.triangles,n);
            body.local=new Vector3[s.Length];for(int i=0;i<s.Length;i++)body.local[i]=Point(v[s[i].a],v[s[i].b],v[s[i].c],s[i]);
            bodies.Add(body);
        }
        foreach(var rig in world.root.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            var parent=rig.GetComponentInParent<HarborCreatureRig>();int n=parent!=null&&parent.Juvenile?8500:19500;
            var mesh=rig.sharedMesh;var rest=mesh.vertices;var bones=rig.bones;
            bodies.Add(new Body{frame=rig.transform,rig=rig,rest=rest,posed=new Vector3[rest.Length],bones=bones,bind=mesh.bindposes,palette=new Matrix4x4[bones.Length],weights=mesh.boneWeights,samples=SampleMesh(rest,mesh.triangles,n)});
        }
    }
    Sample[] SampleMesh(Vector3[] v,int[] t,int count){
        int tris=t.Length/3;float[] cumulative=new float[tris];float total=0;
        for(int j=0;j<tris;j++){int i=j*3;total+=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).magnitude;cumulative[j]=total;}
        if(total<.00001f)return Array.Empty<Sample>();var s=new Sample[count];
        for(int k=0;k<count;k++){
            float target=(k+(float)random.NextDouble())/count*total;int n=Array.BinarySearch(cumulative,target);
            int j=Mathf.Clamp(n>=0?n:~n,0,tris-1)*3;
            float u=(float)random.NextDouble(),w=(float)random.NextDouble();if(u+w>1){u=1-u;w=1-w;}
            s[k]=new Sample{a=t[j],b=t[j+1],c=t[j+2],u=u,v=w};
        }
        return s;
    }
    static Vector3 Point(Vector3 a,Vector3 b,Vector3 c,Sample s)=>a+(b-a)*s.u+(c-a)*s.v;
    Matrix4x4 projection;int imageW,imageH;
    Rect recordedGate;
    public string Take(Texture2D picture,Rect gate){
        recordedGate=gate;
        if(!picture)return "";
        var colors=picture.GetPixels32();imageW=picture.width;imageH=picture.height;
        Array.Clear(depth,0,depth.Length);
        projection=camera.projectionMatrix*camera.worldToCameraMatrix;
        foreach(var body in bodies){
            if(!body.frame.gameObject.activeInHierarchy)continue;
            Matrix4x4 model=body.frame.localToWorldMatrix;
            if(body.rig){
                // Apply the same two-weight palette as the vertex skin, directly into world space.
                for(int j=0;j<body.bones.Length;j++)body.palette[j]=body.bones[j].localToWorldMatrix*body.bind[j];
                var v=body.posed;for(int j=0;j<v.Length;j++){var w=body.weights[j];var p=body.rest[j];
                    v[j]=body.palette[w.boneIndex0].MultiplyPoint3x4(p)*w.weight0+body.palette[w.boneIndex1].MultiplyPoint3x4(p)*w.weight1;}
                foreach(var s in body.samples)Observe(Point(v[s.a],v[s.b],v[s.c],s));
            }else foreach(var p in body.local)Observe(model.MultiplyPoint3x4(p));
        }
        buffer.Clear();int visible=0;for(int i=0;i<depth.Length;i++)if(depth[i]>0)visible++;
        float stride=Mathf.Max(1,visible/(float)MaximumReturns);float next=0;int seen=0;
        for(int i=0;i<depth.Length;i++){
            if(depth[i]<=0)continue;if(seen++<Mathf.FloorToInt(next))continue;next+=stride;
            var p=hit[i];var color=colors[pixel[i]];
            Put(Mathf.RoundToInt((p.x+1800)*12));Put(Mathf.RoundToInt((p.y+90)*48));Put(Mathf.RoundToInt((p.z+500)*16));
            Put((color.r>>3)<<11|(color.g>>2)<<5|color.b>>3);
        }
        return Convert.ToBase64String(buffer.ToArray());
    }
    void Observe(Vector3 pos){
        if(pos.y<.25f)return;
        Vector4 clip=projection*new Vector4(pos.x,pos.y,pos.z,1);
        if(clip.w<=0)return;float x=clip.x/clip.w*.5f+.5f,y=clip.y/clip.w*.5f+.5f;
        x=(x-recordedGate.x)/recordedGate.width;y=(y-recordedGate.y)/recordedGate.height;
        if(x<.01f||x>=.99f||y<.014f||y>=.986f)return;
        int i=(int)(y*GridH)*GridW+(int)(x*GridW);if(depth[i]>0&&depth[i]<clip.w)return;
        depth[i]=clip.w;hit[i]=pos;pixel[i]=Mathf.Min(imageH-1,(int)(y*imageH))*imageW+Mathf.Min(imageW-1,(int)(x*imageW));
    }
    void Put(int value){ushort u=(ushort)Mathf.Clamp(value,0,65535);buffer.Add((byte)u);buffer.Add((byte)(u>>8));}
    static int Read(byte[] b,int i)=>b[i]|(b[i+1]<<8);
    internal static int Decode(string data,List<Vector3> points,List<Color32> colors){
        if(string.IsNullOrEmpty(data))return 0;
        byte[] bytes=Convert.FromBase64String(data);int count=bytes.Length/8;
        for(int i=0;i<count;i++){int k=i*8;points.Add(new Vector3(Read(bytes,k)/12f-1800,Read(bytes,k+2)/48f-90,Read(bytes,k+4)/16f-500));int rgb=Read(bytes,k+6);
            colors.Add(new Color32((byte)(((rgb>>11)&31)*255/31),(byte)(((rgb>>5)&63)*255/63),(byte)((rgb&31)*255/31),255));}
        return count;
    }
}
