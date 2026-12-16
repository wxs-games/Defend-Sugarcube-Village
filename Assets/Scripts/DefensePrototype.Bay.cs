using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private DeploymentBay bay;
        private int revealedUnits;

        // Separate presentation scene. Local -Z points towards the exit.
        private sealed class DeploymentBay
        {
            const int Ink=0x14192c,Steel=0x526486,Light=0x93a3bf,Wall=0x303d59,
                Gold=0xffb350,Ice=0x75dfef,White=0xeee2ce;
            readonly Camera cam;
            readonly Material mat, lens;
            readonly RenderTexture scene;
            readonly CommandBuffer buffer = new CommandBuffer {name="Deployment bay"};
            public readonly RenderTexture target;
            readonly List<Mesh> parts = new List<Mesh>();
            readonly List<Vector3> points=new List<Vector3>(), normals=new List<Vector3>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<int> ids=new List<int>();
            Mesh room,door,body,head,tread;
            int unit=-1;

            public DeploymentBay()
            {
                cam=new GameObject("Deployment preview",typeof(Camera)).GetComponent<Camera>();
                cam.enabled=false;cam.cullingMask=0;cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color32(18,25,43,255);
                cam.allowHDR=false;cam.nearClipPlane=.1f;cam.farClipPlane=45;
                target=new RenderTexture(720,1440,0,RenderTextureFormat.ARGB32);
                scene=new RenderTexture(720,1440,16,RenderTextureFormat.ARGB32);
                cam.targetTexture=scene;
                lens=new Material(Resources.Load<Shader>("DefenseUI/BayLens"));
                mat=new Material(Resources.Load<Shader>("DefenseUI/Bay"));
                cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,buffer);
                Room();room=Bake();
                Box(0,2.5f,0,4,5,.22f,Wall);
                for(int j=0;j<6;j++){
                    Box(0,.44f+j*.83f,-.14f,3.94f,.79f,.14f,Steel);
                    Box(0,.46f+j*.83f,-.24f,3.48f,.56f,.08f,Wall);
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*1.84f,2.5f,-.26f,.22f,5,.22f,Ink);
                    Box(s*1.84f,2.5f,-.39f,.055f,4.5f,.05f,Gold,true);
                }
                door=Bake();
                Box(0,0,0,.64f,.11f,.18f,0x30374a);
                Box(0,.066f,0,.48f,.034f,.09f,Steel);
                for(int s=-1;s<=1;s+=2){
                    Box(s*.256f,.067f,0,.096f,.027f,.138f,0x788291);
                    Drum(s*.311f,0,0,.045f,.059f,Wall,2);
                }
                tread=Bake();
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int col,bool lamp=false)
            {
                int k=points.Count;
                var n=Vector3.Cross(b-a,c-a).normalized;
                var tint=new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,(byte)(lamp?0:255));
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                for(int j=0;j<4;j++){normals.Add(n);colors.Add(tint);}
                ids.Add(k);ids.Add(k+1);ids.Add(k+2);ids.Add(k);ids.Add(k+2);ids.Add(k+3);
            }
            // Chamfered octagonal castings with a bevel along the upper rim.
            void Box(float x,float y,float z,float w,float h,float l,int col,bool lamp=false)
            {
                float cut=Mathf.Min(w,l)*.16f;
                Vector3 P(int i,float t,float inset){
                    float a=w*.5f-inset,b=l*.5f-inset;
                    return new Vector3(x+(i<4?1:-1)*(a-((i&3)==0||(i&3)==3?cut:0)),y+t,z+((i+2)%8<4?-1:1)*(b-((i&3)==1||(i&3)==2?cut:0)));
                }
                float r=Mathf.Min(h*.18f,cut*.55f);
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    var a=P(i,-h/2,0);var b=P(j,-h/2,0);
                    var c=P(i,h/2-r,0);var d=P(j,h/2-r,0);
                    var e=P(i,h/2,r);var f=P(j,h/2,r);
                    Face(a,c,d,b,col,lamp);Face(c,e,f,d,col,lamp);
                    Face(e,new Vector3(x,y+h/2,z),f,f,col,lamp);
                    Face(a,b,new Vector3(x,y-h/2,z),a,col,lamp);
                }
            }
            void Drum(float x,float y,float z,float radius,float length,int col,int axis=0,bool lamp=false)
            {
                var q=axis==0?Quaternion.identity:Quaternion.Euler(axis==1?90:0,0,axis==2?90:0);
                Vector3 a=new Vector3(x,y,z)-q*Vector3.up*length*.5f,b=a+q*Vector3.up*length;
                Vector3 V(int j)=>q*new Vector3(Mathf.Cos(j*Mathf.PI/8),0,Mathf.Sin(j*Mathf.PI/8))*radius;
                for(int i=0;i<16;i++){
                    Vector3 u=V(i),v=V(i+1);
                    Face(a+u,b+u,b+v,a+v,col,lamp);Face(b,b+v,b+u,b,col,lamp);Face(a,a+u,a+v,a,col,lamp);
                }
            }
            Mesh Bake()
            {
                var m=new Mesh(); if(points.Count>65535)m.indexFormat=IndexFormat.UInt32;m.SetVertices(points);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(ids,0);
                points.Clear();normals.Clear();colors.Clear();ids.Clear();parts.Add(m);return m;
            }
            void Room()
            {
                Box(0,-.24f,0,28,.4f,30,Ink);
                Box(0,3,8,25,7,.5f,Wall);
                for(int i=-5;i<=4;i++){
                    Box(0,-.052f,i*1.7f,5,.1f,1.66f,Wall);
                    for(int s=-1;s<=1;s+=2){
                        Box(s*4,-.05f,i*1.7f,2.8f,.1f,1.66f,Steel);
                        Box(s*2.34f,.005f,i*1.7f,.09f,.02f,1.1f,Gold);
                        Box(s*1.2f,.009f,i*1.7f,.82f,.02f,1.7f,Ink);
                        Box(s*1.2f,.025f,i*1.7f,.69f,.02f,1.67f,0x37415a);
                        Box(s*2.84f,.014f,i*1.7f,.14f,.04f,.92f,Ice,true);
                    }
                }
                for(int s=-1;s<=1;s+=2){
                    Box(s*6,3,1,4,7,.45f,Wall);
                    for(int j=0;j<5;j++){
                        float z=1+j*1.5f;
                        Box(s*4.34f,2.65f,z,.95f,5.3f,1.1f,Steel);
                        Box(s*4.34f,1,z,1.26f,2,1.34f,Wall);
                        Box(s*3.83f,3,z,.12f,1.62f,.21f,Ice,true);
                        Box(s*4.1f,2.9f,z-.59f,.15f,1.52f,.11f,White,true);
                        Box(s*4.1f,1.12f,z-.69f,.7f,.26f,.13f,Gold);
                    }
                    for(int j=0;j<6;j++)Box(s*(.4f+j*.65f),2.6f,7.55f,.26f,4,.16f,Steel);
                }
                Box(0,6,3,22,.6f,16,Ink);
                for(int j=0;j<6;j++){
                    Box(0,5.56f,6-j*1.9f,13,.44f,.52f,Wall);
                    for(int side=-1;side<=1;side+=2){
                        Box(side*2,5.29f,6-j*1.9f,1.78f,.11f,.23f,White,true);
                        Box(side*4.44f,2.85f,-.96f-j*1.65f,1,6,1.62f,Wall);
                        Box(side*3.89f,2,-.96f-j*1.65f,.14f,3,.18f,Steel);
                    }
                }
                Box(0,5.4f,1,10,.85f,1,Steel);
                for(int i=-2;i<=2;i++)Box(i*1.4f,5.12f,.42f,1.05f,.12f,.1f,White,true);
            }
            // Same rigid geometry as the sprite bakes, plus independently moving belts.
            const float StarUnit=.0195f;
            const float StarAxleX=69*StarUnit, StarRun=144*StarUnit, StarRadius=22*StarUnit;
            const float StarAxleY=24*StarUnit;
            void BuildCrawler(bool star)
            {
                var data=Resources.Load<TextAsset>(star?"DefenseUI/StarBay":"DefenseUI/FalconBay");
                float step=(star?StarUnit:.021f)/64;
                using(var stream=new System.IO.MemoryStream(data.bytes))
                using(var zip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress))
                using(var reader=new System.IO.BinaryReader(zip)){
                    for(int part=0;part<2;part++){
                        int count=reader.ReadInt32();
                        for(int i=0;i<count;i++){
                            Vector3 ReadPoint()=>new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())*step;
                            var a=ReadPoint();var b=ReadPoint();var c=ReadPoint();
                            byte r=reader.ReadByte(),g=reader.ReadByte(),blue=reader.ReadByte();
                            var n=Vector3.Cross(b-a,c-a).normalized;
                            var tint=new Color32(r,g,blue,(byte)(r>235&&g>115&&blue<162?112:255));
                            int start=points.Count;
                            points.Add(a);points.Add(b);points.Add(c);
                            for(int j=0;j<3;j++){ids.Add(start+j);normals.Add(n);colors.Add(tint);}
                        }
                        if(star){
                            if(part==0){ StarRunningGear(); body=Bake(); }
                            else head=Bake();
                        }else if(part==0){
                            // Close up the recessed areas visible below the sprite camera.
                            Box(0,.79f,-1.72f,1.33f,.19f,.24f,Ink);
                            // The curved housings and their trim are shared with the battle bake.
                            body=Bake();
                        }else{
                            Drum(0,1.905f,0,.662f,.121f,Ink);
                            for(int j=0;j<12;j++){
                                float a=j*Mathf.PI/6;
                                Drum(.676f*Mathf.Cos(a),1.858f,.676f*Mathf.Sin(a),.024f,.054f,Steel);
                            }
                            head=Bake();
                        }
                    }
                }
            }
            Mesh[] owl;
            Vector3[,] pivots;
            Quaternion[,] rotations;
            void LoadOwl()
            {
                if(owl!=null)return;
                var asset=Resources.Load<TextAsset>("DefenseUI/NightBay");
                using(var stream=new System.IO.MemoryStream(asset.bytes))
                using(var zip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress))
                using(var input=new System.IO.BinaryReader(zip)){
                    int count=input.ReadInt32(),frames=input.ReadInt32();
                    owl=new Mesh[count];
                    for(int j=0;j<count;j++){
                        int n=input.ReadInt32(),length=input.ReadInt32();
                        for(int i=0;i<n;i++)points.Add(new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())/128);
                        for(int i=0;i<n;i++)normals.Add(new Vector3(input.ReadSByte(),input.ReadSByte(),input.ReadSByte())/127);
                        for(int i=0;i<n;i++){
                            byte r=input.ReadByte(),g=input.ReadByte(),b=input.ReadByte();
                            colors.Add(new Color32(r,g,b,(byte)(b==255 && g>226 ? 0:255)));
                        }
                        for(int i=0;i<length;i++)ids.Add(input.ReadUInt16());
                        owl[j]=Bake();
                        owl[j].UploadMeshData(true);
                    }
                    pivots=new Vector3[frames,count];rotations=new Quaternion[frames,count];
                    for(int k=0;k<frames;k++)for(int j=0;j<count;j++){
                        Matrix4x4 a=Matrix4x4.identity;
                        for(int row=0;row<3;row++)for(int col=0;col<4;col++)a[row,col]=input.ReadSingle();
                        pivots[k,j]=a.GetColumn(3);
                        rotations[k,j]=Quaternion.LookRotation(a.GetColumn(2),a.GetColumn(1));
                    }
                }
            }
            void DrawOwl(float t,float z)
            {
                float key=t*(pivots.GetLength(0)-1);
                int k=Mathf.Min((int)key,pivots.GetLength(0)-2);
                var root=Matrix4x4.TRS(new Vector3(0,.51f,z),Quaternion.Euler(-90,0,0),Vector3.one*.0155f);
                for(int j=0;j<owl.Length;j++){
                    var pos=Vector3.Lerp(pivots[k,j],pivots[k+1,j],key-k);
                    var q=Quaternion.Slerp(rotations[k,j],rotations[k+1,j],key-k);
                    buffer.DrawMesh(owl[j],root*Matrix4x4.TRS(pos,q,Vector3.one),mat,0,0);
                }
            }
            void StarRunningGear()
            {
                // Six wheel stations along the longer straight section of each belt.
                for(int side=-1;side<=1;side+=2){
                    float x=side*StarAxleX;
                    for(int j=0;j<6;j++){
                        float z=StarRun*(j/5f-.5f);
                        float r=(j==0||j==5)?.36f:.275f;
                        Drum(x,StarAxleY,z,r,.736f,Ink,2);
                        Drum(x,StarAxleY,z,r*.80f,.749f,Steel,2);
                        Drum(x,StarAxleY,z,r*.58f,.761f,Wall,2);
                        Drum(x,StarAxleY,z,r*.21f,.773f,Light,2);
                    }
                }
            }

            void Build(int id)
            {
                if(body){parts.Remove(body);parts.Remove(head);Destroy(body);Destroy(head);}
                unit=id;
                if(id<2){BuildCrawler(id==1);return;}
                LoadOwl();
                Drum(0,.135f,0,1.56f,.18f,Ink);
                Drum(0,.21f,0,1.5f,.04f,Ice,0,true);
                Drum(0,.245f,0,1.46f,.045f,Steel);
                Drum(0,.274f,0,1.33f,.026f,Wall);
                for(int j=0;j<24;j++)Drum(1.42f*Mathf.Cos(j*Mathf.PI/12),.275f,1.42f*Mathf.Sin(j*Mathf.PI/12),.028f,.02f,Gold);
                body=Bake();
                head=null;
            }
            void Draw(Mesh m,Vector3 pos,Quaternion rot)=>buffer.DrawMesh(m,Matrix4x4.TRS(pos,rot,Vector3.one),mat,0,0);
            public void Render(int id,float t)
            {
                buffer.Clear();
                if(unit!=id)Build(id);
                float open=Mathf.SmoothStep(0,1,t/.36f),drive=Mathf.SmoothStep(0,1,(t-.19f)/.59f);
                mat.SetFloat("_Power",Mathf.SmoothStep(0,1,t/.45f));
                // Keep the Star camera under the forward beam during the dolly.
                float eyeY=id==1?4.36f+.48f*t:(id==0?3.92f:2.31f)+1.38f*t;
                cam.transform.position=new Vector3(1.07f+2.91f*t,eyeY,-8.3f+1.5f*t);
                cam.transform.LookAt(new Vector3(0,id==0?1.13f:1.54f,1.3f-1.52f*drive));
                cam.fieldOfView=Camera.HorizontalToVerticalFieldOfView(44-8*t,.5f);
                Draw(room,Vector3.zero,Quaternion.identity);
                float z=4.25f-4.51f*drive;
                for(int s=-1;s<=1;s+=2){
                    Draw(door,new Vector3(s*(2+open*4),0,1),Quaternion.identity);
                    if(id==2)continue;
                    float run=id==0?2.688f:StarRun,r=id==0?.378f:StarRadius;
                    float loop=2*run+2*Mathf.PI*r;
                    int links=id==0?44:32;
                    for(int j=0;j<links;j++){
                        float f=Mathf.Repeat(j*loop/links+z,loop);
                        float a=Mathf.Clamp((f-run)/r,0,Mathf.PI)+Mathf.Max(0,(f-2*run)/r-Mathf.PI);
                        float along=Mathf.Clamp(f,0,run)-Mathf.Clamp(f-run-Mathf.PI*r,0,run)-run/2;
                        var pos=new Vector3(s*(id==0?1.386f:StarAxleX),(id==0?.447f:StarAxleY)+r*Mathf.Cos(a),z+along+r*Mathf.Sin(a));
                        var scale=id==0?new Vector3(1.31f,.79f,.92f):new Vector3(38*StarUnit/.64f,.57f,loop/(links*.18f)*.96f);
                        buffer.DrawMesh(tread,Matrix4x4.TRS(pos,Quaternion.Euler(a*Mathf.Rad2Deg,0,0),scale),mat,0,0);
                    }
                }
                mat.SetFloat("_UnitZ",z);
                mat.SetFloat("_Faceted",id<2?1:0);
                Draw(body,new Vector3(0,0,z),Quaternion.identity);
                if(id==2) DrawOwl(t,z);
                else {
                    var pose=id==1 ? Quaternion.identity : Quaternion.Euler(0,8-16*Mathf.SmoothStep(0,1,(t-.43f)*2.7f),0);
                    Vector3 pivot=Vector3.up*(id==1?93*StarUnit:2.1f);
                    Draw(head,new Vector3(0,.024f*Mathf.Sin(drive*38),z)+pivot-pose*pivot,pose);
                }
                var previousTarget=RenderTexture.active;
                try { cam.Render(); Graphics.Blit(scene,target,lens); }
                finally { RenderTexture.active=previousTarget; }
            }
            public void Sleep()
            {
                buffer.Clear();
                target.Release();scene.Release();
            }
            public void Release()
            {
                if(cam){cam.RemoveAllCommandBuffers();cam.targetTexture=null;Destroy(cam.gameObject);}
                buffer.Release();
                if(mat)Destroy(mat);
                if(lens)Destroy(lens);
                if(scene){scene.Release();Destroy(scene);}
                if(target){target.Release();Destroy(target);}
                foreach(var part in parts) Destroy(part);
            }
        }
    }
}
