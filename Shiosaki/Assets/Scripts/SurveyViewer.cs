using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Orbits only the coloured surface returns captured through the live lens.</summary>
internal sealed class SurveyViewer {
    readonly Camera camera;
    readonly MeshFilter filter;
    readonly Material material;
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> pigment=new List<Color32>();
    readonly RenderTexture target;
    Vector3 center;float radius,yaw,pitch,zoom=1;
    public RenderTexture Image=>target;
    public int Count=>points.Count;
    public float Yaw=>yaw;
    public SurveyViewer(Transform parent){
        var viewer=new GameObject("Reconstruction camera");viewer.transform.SetParent(parent,false);camera=viewer.AddComponent<Camera>();
        camera.enabled=false;camera.cullingMask=1<<29;camera.depth=-2;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.037f,.070f,.077f);camera.allowHDR=false;camera.farClipPlane=4000;camera.nearClipPlane=.5f;camera.fieldOfView=39;
        target=new RenderTexture(1040,585,24,RenderTextureFormat.ARGB32){name="Survey camera",filterMode=FilterMode.Bilinear};target.Create();camera.targetTexture=target;
        var obj=new GameObject("Recorded depth returns");obj.layer=29;obj.transform.SetParent(parent,false);
        filter=obj.AddComponent<MeshFilter>();material=new Material(Resources.Load<Shader>("Optics/RangeReturns"));
        var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    public void Show(TapeRecord record,int idx,bool whole){
        points.Clear();pigment.Clear();Vector3 subject=Vector3.zero;int markCount=0;
        foreach(var card in record.cards){if(!whole&&card!=record.cards[idx])continue;
            if(RangeSurvey.Decode(card.ranges,points,pigment)>0){subject+=card.anchor;markCount++;}}
        center=markCount>0?subject/markCount:new Vector3(0,31,178);
        radius=whole?372:Mathf.Clamp(record.cards[idx].span*1.55f,93,375);
        if(filter.sharedMesh)UnityEngine.Object.Destroy(filter.sharedMesh);
        var mesh=new Mesh{name="Measured surfaces",indexFormat=points.Count*4>65520?IndexFormat.UInt32:IndexFormat.UInt16};
        var vertices=new Vector3[points.Count*4];var colors=new Color32[vertices.Length];var uv=new Vector2[vertices.Length];var indices=new int[points.Count*6];
        for(int i=0;i<points.Count;i++){
            int k=i*4,j=i*6;for(int m=0;m<4;m++){vertices[k+m]=points[i];colors[k+m]=pigment[i];}
            uv[k]=new Vector2(-1,-1);uv[k+1]=new Vector2(-1,1);uv[k+2]=new Vector2(1,1);uv[k+3]=new Vector2(1,-1);
            indices[j]=k;indices[j+1]=k+1;indices[j+2]=k+2;indices[j+3]=k;indices[j+4]=k+2;indices[j+5]=k+3;
        }
        mesh.vertices=vertices;mesh.colors32=colors;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();filter.sharedMesh=mesh;
        material.SetFloat("_DiscSize",whole?1.8f:Mathf.Clamp(record.cards[idx].span*.0095f,.65f,2.15f));
        yaw=-9;pitch=11;zoom=1;camera.enabled=true;Position();
    }
    public void Orbit(float dx,float dy){yaw=Mathf.Repeat(yaw+dx+180,360)-180;pitch=Mathf.Clamp(pitch+dy,-8,73);Position();}
    public void Zoom(float f){zoom=Mathf.Clamp(zoom*f,.48f,2.3f);Position();}
    void Position(){Vector3 offset=Quaternion.Euler(pitch,yaw,0)*Vector3.back*radius*zoom;camera.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset,Vector3.up));}
    public void Close(){camera.enabled=false;}
}
