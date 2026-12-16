using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // A single transparent mesh under the combat sprites. Its coordinate system
        // matches Tools/frontier_ground.py, including the overscan for camera shake.
        private sealed class RegionMotion
        {
            readonly Mesh mesh = new Mesh { name = "Weather and terrain" };
            readonly Transform root;
            readonly List<Vector3> vertices = new List<Vector3>(2048);
            readonly List<Color32> colors = new List<Color32>(2048);
            readonly List<int> indices = new List<int>(3072);
            int region = -1;
            bool garden;
            int repaired;
            float t;
            static readonly int[] IceLights = { 132, 365, 603, 765 };
            static readonly Color32 Amber = new Color32(239, 174, 87, 255);
            static readonly Color32 Ice = new Color32(140, 205, 223, 255);

            public RegionMotion(SpriteRenderer terrain)
            {
                var go = new GameObject("Chapter environment");
                root = go.transform;
                root.SetParent(terrain.transform, false);
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = terrain.sharedMaterial;
                mr.sortingLayerID = terrain.sortingLayerID;
                mr.sortingOrder = terrain.sortingOrder + 1;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            public void Dispose()
            {
                if (root) Object.Destroy(root.gameObject);
                Object.Destroy(mesh);
            }

            public void SetRegion(int chapter, Bounds bounds, bool miniature, int progress)
            {
                garden=miniature;
                repaired=progress;
                region = chapter;
                root.localPosition = bounds.center;
                root.localScale = new Vector3(bounds.size.x / 571f, bounds.size.y / 1201f, 1f);
                t = 0;
                Advance(0);
            }

            public void Advance(float delta)
            {
                if (region < 0) return;
                t += delta;
                vertices.Clear();
                colors.Clear();
                indices.Clear();
                if(garden && region>0) GardenWeather();
                else switch (region)
                {
                    case 0: Forest(); break;
                    case 1: City(); break;
                    case 2: Glacier(); break;
                    case 3: Furnace(); break;
                    case 4: Ocean(); break;
                    case 5: Rift(); break;
                }
                if(garden) Wayside();
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
            }

            static Vector3 Local(Vector2 p) => new Vector3(p.x - 270, 585 - p.y, 0);
            static Vector2 Polar(float a, float r) => new Vector2(Cos(a) * r, Sin(a) * r);
            static float Side(int side, float x) => side == 0 ? x : 540 - x;
            static Color32 Fade(Color32 color, float alpha)
            {
                color.a = (byte)(Clamp01(alpha) * 255);
                return color;
            }

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
            {
                int n = vertices.Count;
                vertices.Add(Local(a)); vertices.Add(Local(b)); vertices.Add(Local(c)); vertices.Add(Local(d));
                for (int i = 0; i < 4; i++) colors.Add(color);
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
                indices.Add(n); indices.Add(n+2); indices.Add(n+3);
            }

            void Stroke(Vector2 a, Vector2 b, float width, Color32 color)
            {
                Vector2 v = new Vector2(a.y - b.y, b.x - a.x).normalized * (width * .5f);
                Quad(a-v,b-v,b+v,a+v,color);
            }

            void Kite(Vector2 p, float w, float h, Color32 color)
            {
                Vector2 x = Vector2.right * w, y = Vector2.up * h;
                Quad(p-x,p-y,p+x,p+y,color);
            }

            void Arc(Vector2 p, float radius, float aspect, float start, float sweep, int steps, float w, Color32 color)
            {
                Vector2 last = default;
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 offset = Polar(start + sweep*i/steps, radius);
                    offset.y *= aspect;
                    Vector2 next = p + offset;
                    if (i > 0) Stroke(last, next, w, color);
                    last = next;
                }
            }

            void Lamp(Vector2 p, float k, float height)
            {
                Kite(p, 12, height+8, Fade(Amber, .19f*k));
                Kite(p, 7, height+3, Fade(Amber, .42f*k));
                Stroke(p-Vector2.up*height, p+Vector2.up*height, 5, Fade(new Color32(255,235,125,255), k));
            }

            void Forest()
            {
                // The daylight plate has painted reflectors. Animate only the passing leaves.
                for (int i = 0; i < 22; i++)
                {
                    float k = Repeat(t*(.084f+.013f*(i%5))+.618f*i,1);
                    float phase = t*3+i*7;
                    Vector2 p = new Vector2(Side(i%2, 15+k*(89+i%4*29)+16*Sin(phase*.6f)),
                        Repeat(i*193+145*k+7*Sin(phase),840)-12);
                    Vector2 axis = Polar(phase*.6f+Sin(phase), 5);
                    Vector2 wing = Polar(phase*.6f+Sin(phase)+PI/2, 1.9f+1.1f*Sin(phase));
                    float a = .83f*Sin(k*PI);
                    Quad(p-axis,p-wing,p+axis,p+wing,Fade(i%3==0 ? Amber : new Color32(64,131,92,255),a));
                    Stroke(p-axis,p+axis,.9f,Fade(new Color32(217,190,83,255),a));
                }
            }

            // Keep the middle of the lane legible, especially during a swarm.
            void Wayside()
            {
                var ink=new Color32(92,54,34,255);
                var straw=new Color32(255,206,110,255);
                var pine=new Color32(29,99,79,255);
                var shade=new Color32(77,38,18,71);
                for(int side=0;side<2;side++)
                {
                    float sign=side==0?1:-1;
                    for(int n=0;n<3;n++)
                    {
                        float y=438+n*170+47*side+12*Sin(region*4+n);
                        var origin=new Vector2(Side(side,8),y);
                        Vector2 post=origin+new Vector2(sign*9,-21);
                        if(repaired<2)
                        {
                            // Crossed splinters and a split post at the abandoned path.
                            for(int j=0;j<(repaired==0?4:1);j++)
                            {
                                var a=origin+new Vector2(sign*(6+j*2),j*11-19);
                                Vector2 b=a+Polar(j*2+side+region*5,15+3*j);
                                Stroke(a+Vector2.up*3,b+Vector2.up*3,6,shade);
                                Stroke(a,b,5,ink);Stroke(a,b,3,new Color32(182,112,55,255));
                                Stroke(a,b*.6f+a*.4f,1,straw);
                            }
                        }
                        if(repaired>=1)
                        {
                            Vector2 basePt=origin+new Vector2(sign*6,9);
                            if(repaired==1) post=basePt+new Vector2(sign*6,-17);
                            Stroke(basePt,basePt+new Vector2(sign*15,6),10,shade);
                            Stroke(basePt,post,11,ink);Stroke(basePt,post,8,new Color32(176,92,41,255));
                            Stroke(basePt+Vector2.right*2,post+Vector2.right*2,2,straw);
                            Stroke(post-Vector2.right*5,post+Vector2.right*5,5,ink);
                            Stroke(post-Vector2.right*4,post+Vector2.right*4,3,straw);
                            if(repaired>=2)
                            {
                                // Cloth waymark stitched to the rebuilt trail.
                                Vector2 a=post+Vector2.up*5;
                                Vector2 b=a+new Vector2(sign*18,1.7f*Sin(t*3+side+n));
                                Vector2 d=Vector2.up*12;
                                Quad(a,b,b+d,a+d,pine);
                                Stroke(a,b,1.5f,straw);
                                Kite((a+b+d)*.5f,3,3.8f,straw);
                                if(n<2)
                                {
                                    Vector2 prev=basePt;
                                    for(int j=1;j<=10;j++)
                                    {
                                        float f=j*.1f;
                                        Vector2 next=new Vector2(Side(side,14-9*Sin(f*PI)),basePt.y+f*(149+12*(Sin(region*4+n+1)-Sin(region*4+n))));
                                        Stroke(prev,next,3,ink);Stroke(prev,next,1.7f,straw);prev=next;
                                    }
                                }
                            }
                        }
                    }
                    for(int plant=0;plant<5;plant++)
                    {
                        float y=383+plant*134+side*42+19*Sin(plant*7+region);
                        Vector2 rootPt=new Vector2(Side(side,-1),y);
                        float phase=plant*3.41f+side*2.7f+t*2.75f;
                        float wind=Sin(phase)*.19f+.083f*Sin(phase*1.87f);
                        float growth=.59f+.136f*repaired;
                        Vector2 mid=rootPt+new Vector2(sign*(10+2*wind),-17)*growth;
                        Vector2 tip=mid+new Vector2(sign*(8+26*wind),-18+wind*11)*growth;
                        var dark=repaired==0 ? new Color32(116,77,34,255) : new Color32(48,101,35,255);
                        var light=repaired==0 ? new Color32(198,146,62,255) : new Color32(159,205,50,255);
                        Stroke(rootPt,mid,3.6f,dark);Stroke(mid,tip,2.7f,dark);
                        for(int j=0;j<5;j++)
                        {
                            float f=j*.24f;
                            Vector2 a=f<.5f?Vector2.Lerp(rootPt,mid,f*2):Vector2.Lerp(mid,tip,f*2-1);
                            float angle=(j%2==0?-.58f:-1.93f)+wind*(1+f)+.19f*Sin(phase+j);
                            Vector2 axis=Polar(angle,(22-2*j)*growth);
                            axis.x*=sign;
                            Vector2 cross=new Vector2(-axis.y,axis.x)*.29f;
                            Vector2 c=a+axis*.44f;
                            Quad(a,c-cross,a+axis,c+cross,dark);
                            Quad(a,c+cross*.81f,a+axis*.92f,c,light);
                            Stroke(a,c+axis*.29f,1,light);
                        }
                        if(repaired==3 || (repaired==2 && plant%2==0))
                        {
                            for(int j=0;j<6;j++)
                            {
                                var petal=Polar(j*PI/3+wind,4.5f);
                                Kite(tip+petal,3.5f,3.8f,region%2==0?new Color32(255,251,214,255):new Color32(255,157,132,255));
                            }
                            Kite(tip,3.1f,3.1f,Amber);
                        }
                    }
                }
                if(repaired==0 && (region==0 || region==1 || region==4))
                    for(int i=0;i<54;i++)
                    {
                        float k=Repeat(t*(.77f+.051f*(i%5))+i*.319f,1);
                        Vector2 p=new Vector2(Repeat(i*113.67f-108*k,565),k*1130);
                        Stroke(p,p+new Vector2(-2,14),1.2f,Fade(new Color32(219,246,255,255),Sin(k*PI)*.48f));
                    }
            }

            void GardenWeather()
            {
                var white=new Color32(255,252,226,255);
                for(int i=0;i<20;i++)
                {
                    float phase=t*(.72f+.08f*(i%6))+i*2.37f;
                    float k=Repeat(t*(.081f+.012f*(i%4))+.618f*i,1);
                    float alpha=Sin(k*PI);
                    var p=new Vector2(Side(i%2,16+Repeat(i*47.51f,94)+11*Sin(phase)),Repeat(183*i+114*k,905));
                    if(region==1)
                    {
                        // Water beads brighten then roll off the edge.
                        p.y=Repeat(193*i,396)+29*k*k;
                        p.x=Side(i%2,12+Repeat(i*39.3f,69));
                        Arc(p,3.1f,1.24f,.38f,2.5f,7,1,Fade(new Color32(60,100,41,255),alpha*.37f));
                        Arc(p,2.6f,1.24f,3.5f,2.1f,6,1,Fade(white,alpha*.88f));
                        Kite(p-Vector2.one,1.14f,1.68f,Fade(white,alpha));
                    }
                    else if(region==2 || region==5)
                    {
                        float a=Pow(Max(0,Cos(phase*2.1f)),6);
                        p.y=Repeat(i*137,660);
                        p.x=Side(i%2,11+Repeat(i*21.43f,90));
                        var glint=Fade(white,a*.94f);
                        Kite(p,1,6*a,glint);
                        Kite(p,4.4f*a,.93f,glint);
                        if(region==5)
                        {
                            p.y+=26+36*k;
                            Vector2 axis=Polar(phase,2.8f);
                            Stroke(p-axis,p+axis,1.7f,Fade(i%3==0?Amber:new Color32(211,86,123,255),.63f*alpha));
                        }
                    }
                    else if(region==3)
                    {
                        p.y=Repeat(i*143,921)-89*k;
                        p.x+=15*Sin(phase*2);
                        Kite(p,1.7f,1.3f,Fade(white,alpha*.69f));
                        Kite(p+new Vector2(5,6*Cos(phase)),.85f,.81f,Fade(white,alpha*.75f));
                    }
                    else
                    {
                        var ripple=new Vector2(Side(i%2,3+4*Sin(phase)),193+Repeat(i*127,844)+18*k);
                        Stroke(ripple,ripple+new Vector2(1,7),1.5f,Fade(white,.74f*alpha));
                        if(i%3==0)
                        {
                            Vector2 axis=Polar(phase,5.1f);
                            Vector2 edge=Polar(phase+PI/2,2.2f+Cos(phase));
                            Quad(p-axis,p-edge,p+axis,p+edge,Fade(new Color32(239,100,125,255),.79f*alpha));
                            Stroke(p-axis,p+axis,1,Fade(white,.64f*alpha));
                        }
                    }
                }
            }

            void City()
            {
                for (int i = 0; i < 6; i++)
                {
                    int s = i%2;
                    Lamp(new Vector2(Side(s,55),60+342*(i/2)-14*(i/4)), .5f+.46f*Sin(5*t+i), 2);
                    for (int j = 0; j < 3; j++)
                    {
                        float k = Repeat(t*1.35f+.41f*j+.13f*i,1);
                        Vector2 p = new Vector2(Side(s,85+19*j),90+259*(i/2)+45*s+5*Sin(j+i));
                        Arc(p,2+15*k,.38f,0,2*PI,12,1.3f,Fade(Ice,.54f*(1-k)));
                        if (k < .22f) Kite(p,1,5-20*k,Fade(Ice,.65f));
                    }
                }
                for (int i = 0; i < 113; i++)
                {
                    float y = Repeat(i*391+t*(440+62*(i%5)),1130)-25;
                    Vector2 p = new Vector2(Repeat(i*173-y*.29f,560)-10,y);
                    Stroke(p,p+new Vector2(-4,14)*(1+i%4*.2f),1,Fade(Ice,.09f+.042f*(i%4)));
                }
            }

            void Glacier()
            {
                for (int j = 0; j < 8; j++)
                    Lamp(new Vector2(Side(j/4,66),IceLights[j%4]),.51f+.49f*Cos(3*t+j),3);
                for (int i = 0; i < 108; i++)
                {
                    float phase = i*1.37f+t*1.6f;
                    float x = Repeat(i*179+t*(33+i%5*13)+16*Sin(phase),572)-16;
                    float y = Repeat(i*233+t*(29+i%7*6)+7*Cos(phase),1120)-10;
                    float r = .9f+i%4*.43f;
                    Kite(new Vector2(x,y),r*1.17f,r,Fade(Ice,.5f+.23f*Sin(phase)));
                }
                for (int i = 0; i < 10; i++)
                {
                    float k = Repeat(t*.51f+i*.383f,1);
                    Vector2 p = new Vector2(k*718-86,Repeat(217*i,752)+36*Sin(PI*k));
                    Arc(p,44,.19f,PI*.38f,2.5f,7,1.7f,Fade(Ice,.27f*Sin(k*PI)));
                }
            }

            void Furnace()
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector2 p = new Vector2(Side(i%2,35),112+280*(i/2));
                    for (int j = 0; j < 6; j++)
                    {
                        float a = (i%2==0 ? t : -t)*1.74f + j*PI/3 + i;
                        Vector2 b = p+Polar(a+.15f,25), c = p+Polar(a+.79f,24);
                        Quad(p+Polar(a-.19f,5),b,c,p+Polar(a+.26f,7),new Color32(46,36,48,255));
                        Stroke(b,c,2,Fade(Amber,.63f));
                        Stroke(b,p+Polar(a-.19f,5),1.6f,new Color32(109,70,53,255));
                    }
                    Arc(p,4,1,0,PI*2,9,6,new Color32(99,63,54,255));
                    Kite(p,4,4,Fade(Amber,.8f));
                }
                for (int i = 0; i < 64; i++)
                {
                    float k = Repeat(.771f*i+t*(.295f+.062f*(i%4)),1);
                    Vector2 p = new Vector2(Side(i%2,28+Repeat(i*43,85)+k*36+Sin(i+t*4)*9),127+i%6*138-150*k);
                    Kite(p,1.8f,4.2f,Fade(Amber,Sin(PI*k)));
                    Kite(p,4,7,Fade(Amber,.13f*Sin(PI*k)));
                }
            }

            void Ocean()
            {
                for (int i = 0; i < 6; i++)
                {
                    int s = i%2;
                    float y = 143+257*(i/2);
                    Lamp(new Vector2(Side(s,77),y-6),.5f+.5f*Cos(t*3-i*1.7f),4);
                    for (int j = 0; j < 2; j++)
                    {
                        float k = Repeat(t*.71f+.5f*j+.12f*i,1);
                        float a = (s==0 ? PI : 0)-1.14f;
                        Vector2 p = new Vector2(Side(s,60),y+4);
                        Arc(p,39+30*k,.83f,a,2.28f,17,2.7f,Fade(Ice,.58f*Sin(k*PI)));
                        Arc(p,43+30*k,.84f,a+.22f,1.42f,10,1.2f,Fade(Ice,.4f*Sin(k*PI)));
                    }
                }
                for (int i = 0; i < 48; i++)
                {
                    float y = Repeat(i*179+t*(42+9*(i%3)),840)-20;
                    float x = 14+13*Sin(i+t*2);
                    if (Abs(Repeat(y-143+128.5f,257)-128.5f)<38) x-=13;
                    Vector2 p = new Vector2(Side(i%2,x),y);
                    float k = .31f+.25f*Sin(t*3+i);
                    Stroke(p- new Vector2(14,-5),p,2,Fade(Ice,k));
                    Stroke(p,p+new Vector2(11,2),1.5f,Fade(Ice,k));
                }
            }

            void Rift()
            {
                Vector2 hub = new Vector2(270,400);
                var violet = new Color32(152,89,255,255);
                for (int i = 0; i < 3; i++)
                {
                    float r = i==0 ? 36 : i==1 ? 78 : 127;
                    for (int j = 0; j < 3; j++)
                    {
                        float a = (i==1 ? -.56f : .38f)*t+j*2*PI/3+i;
                        Arc(hub,r,1,a,.82f,18,2,Fade(violet,.48f));
                        Kite(hub+Polar(a,r),3,6,Fade(violet,.68f));
                    }
                }
                for (int i = 0; i < 40; i++)
                {
                    float k = Repeat(i*.359f+t*.23f,1);
                    Vector2 p = new Vector2(Side(i%2,20+Repeat(i*47,92)+8*Sin(t*2+i)),Repeat(i*173-128*k,838)-18);
                    float h = 3+i%6;
                    Kite(p,h*.55f,h,Fade(violet,.8f*Sin(PI*k)));
                    Kite(p-Vector2.up*h*.4f,h*.39f,h*.44f,Fade(Ice,.74f*Sin(PI*k)));
                }
            }
        }
    }
}
