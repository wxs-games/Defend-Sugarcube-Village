using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        readonly int[] elementSnapshot=new int[(int)Upgrade.MechSwarm+1];
        readonly float[] cooldowns=new float[5], periods={2.6f,4.8f,6.2f,5.1f,.55f};
        readonly Vector2[] centers=new Vector2[5], chain=new Vector2[7];
        readonly Enemy[] linked=new Enemy[7];
        readonly Color[] hues={new Color32(115,126,255,255),new Color32(71,231,255,255),
            new Color32(188,93,255,255),new Color32(255,135,40,255),new Color32(255,211,60,255)};
        int chainCount,bee;
        float elementClock,elementSound;
        Mesh elementMesh;
        Material elementMaterial;
        readonly List<Vector3> ev=new List<Vector3>(4096);
        readonly List<Color32> ec=new List<Color32>(4096);
        readonly List<int> ei=new List<int>(6144);

        void ClearElements()
        {
            ClearGardenCasts();
            if(elementMesh && elementMesh.vertexCount>0)elementMesh.Clear();
            elementClock=0;relayActive=frostActive=coreActive=false;
            for(int i=0;i<5;i++)cooldowns[i]=0;
        }

        // A single transparent mesh batches all animated accents in playfield coordinates.
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int n=ev.Count;
            ev.Add(a);ev.Add(b);ev.Add(c);ev.Add(d);
            for(int i=0;i<4;i++)ec.Add(color);
            ei.Add(n);ei.Add(n+1);ei.Add(n+2);ei.Add(n);ei.Add(n+2);ei.Add(n+3);
        }
        static Vector2 Polar(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        static Color Fade(Color c,float f){c.a=Mathf.Clamp01(f);return c;}
        void Stroke(Vector2 a,Vector2 b,float w,Color c)
        {
            var p=Vector2.Perpendicular(b-a).normalized*(.5f*w);
            Quad(a+p,b+p,b-p,a-p,c);
        }
        void Halo(Vector2 p,float r,float w,Color c,float phase=0,float turn=1,float aspect=1)
        {
            var prev=Vector2.zero;
            int steps=Mathf.CeilToInt(40*turn);
            for(int i=0;i<=steps;i++){
                var u=Polar(phase+6.283185f*turn*i/steps);u.y*=aspect;
                if(i>0)Quad(p+prev*r,p+u*r,p+u*(r-w),p+prev*(r-w),c);
                prev=u;
            }
        }
        void Prism(Vector2 p,Vector2 axis,Color c)
        {
            var w=Vector2.Perpendicular(axis)*.32f;
            Quad(p-axis,p+w,p+axis,p, c);
            Quad(p-axis,p-w,p+axis,p,Color.Lerp(c,Color.white,.75f));
        }
        void Bolt(Vector2 a,Vector2 b,float alpha,Color c)
        {
            var v=Vector2.Perpendicular(b-a).normalized;
            int steps=Mathf.Clamp(Mathf.CeilToInt((a-b).magnitude*7),5,35);
            Vector2 prev=a;
            for(int j=1;j<=steps;j++){
                var p=Vector2.Lerp(a,b,j/(float)steps);
                if(j<steps)p+=v*(.135f*Mathf.Sin(j*27.7f+Mathf.Floor(elementClock*23)*12.3f));
                Stroke(prev,p,.155f,Fade(c,.24f*alpha));
                Stroke(prev,p,.065f,Fade(c,alpha));
                Stroke(prev,p,.023f,Fade(Color.white,alpha));
                if(j%5==2)Stroke(p,p+v*.19f+(b-a).normalized*.14f,.014f,Fade(c,alpha));
                prev=p;
            }
        }
        static bool Anchored(Enemy e)=>e.Type==EnemyType.Boss || e.Type==EnemyType.Colossus || e.Type==EnemyType.BuildCarrier;
        void ElementHit(Enemy e,float amount,int chill=0)
        {
            DamageEnemy(e,amount,chill,Vector2.up,.18f);
        }
        bool HasElement(Upgrade u)=>upgradeRanks[(int)u]>0;
        string EvolutionHint(Upgrade u)
        {
            bool Pair(Upgrade a,Upgrade b)=>(u==a && HasElement(b)) || (u==b && HasElement(a));
            bool relay=Pair(Upgrade.ArcRelay,Upgrade.MechSwarm);
            bool frost=Pair(Upgrade.ArcRelay,Upgrade.IceBloom);
            if(relay && frost)return "进化 · 蜂群电网 + 霜雷爆裂";
            if(relay)return "进化 · 蜂群电网，接力放电";
            if(frost)return "进化 · 霜雷爆裂，冰区再爆";
            if(Pair(Upgrade.OrbitRay,Upgrade.GravityWell))return "进化 · 星核坍缩，追加光柱";
            return null;
        }
        bool relayActive, frostActive, coreActive;
        Vector2 BeePoint(int j)
        {
            float t=elementClock;
            return new Vector2((j-1)*1.56f+.43f*Mathf.Sin(t*1.9f+j),
                GateY+.78f+.24f*Mathf.Sin(t*3+j*2)+.18f*Mathf.Cos(t*1.9f+j));
        }
        void DrawWorkerBee(int j,Vector2 b)
        {
            float t=elementClock;
            float bank=-.22f*Mathf.Cos(t*1.9f+j);
            Vector2 right=Polar(bank),up=Vector2.Perpendicular(right);
            Vector2 P(float x,float y)=>b+right*x+up*y;
            Color dark=new Color32(3,4,12,255),steel=new Color32(126,152,187,255);
            Color gold=new Color32(255,166,25,255),light=new Color32(255,238,154,255);
            Stroke(P(-.29f,0),P(.29f,0),.102f,dark);
            Stroke(P(-.29f,0),P(.29f,0),.045f,steel);
            for(int side=-1;side<=1;side+=2){
                var h=P(side*.26f,.02f);
                var a=Polar(t*28*side+j);
                var blade=new Vector2(a.x,a.y*.67f)*.118f;
                Prism(h-up*.145f,up*(.076f+.031f*Mathf.Sin(43*t+j)),hues[1]);
                Halo(h,.156f,.156f,dark,0,1,.77f);
                Halo(h,.134f,.028f,gold,0,1,.77f);
                Halo(h,.135f,.02f,light,.5f, .34f,.77f);
                Stroke(h-blade,h+blade,.027f,steel);
                Stroke(h-blade*.83f,h+blade*.83f,.011f,Color.white);
                Halo(h,.038f,.038f,hues[1]);
                Quad(P(.07f*side,.075f),P(.16f*side,.21f),P(.19f*side,.16f),P(.14f*side,.015f),gold);
            }
            Halo(P(0,-.132f),.106f,.106f,dark,0,1,1.42f);
            Prism(P(0,-.09f),up*.225f,dark);
            for(int i=0;i<3;i++){
                float w=.087f-.018f*i,y=-.105f-i*.055f;
                Stroke(P(-w,y),P(w,y),.034f,gold);
            }
            Halo(b,.165f,.165f,dark,0,1,1.13f);
            Halo(P(0,.024f),.14f,.14f,gold);
            Halo(P(0,.058f),.112f,.112f,light);
            Stroke(P(-.118f,.047f),P(.118f,.047f),.099f,dark);
            Stroke(P(-.075f,.049f),P(.075f,.049f),.042f,hues[1]);
            Prism(P(0,.053f),up*.037f,Color.white);
            Stroke(P(-.048f,-.056f),P(.048f,-.056f),.024f,dark);
        }
        void CastElement(int k,Enemy target)
        {
            var p=EnemyAimPoint(target);
            if(k==1 || k==2){
                // Select a group once per cast, preferring survivors over nearly defeated stragglers.
                int bestScore=-1;
                foreach(var candidate in enemies){
                    var center=EnemyAimPoint(candidate);
                    if(candidate.Health<=0 || center.y>5.35f)continue;
                    int score=0;
                    foreach(var e in enemies)
                        if(e.Health>0 && (EnemyAimPoint(e)-center).sqrMagnitude<2.25f)
                            score+=!Anchored(e) && e.Health>12 ? 3 : 1;
                    if(score>bestScore){bestScore=score;p=center;}
                }
            }
            if(k==3){
                p.x=Mathf.Clamp(p.x,-1.4f,1.4f);
                p.y=Mathf.Max(GateY+.45f,p.y-Mathf.Min(1.1f,target.Speed*.9f));
            }
            centers[k]=p;
            cooldowns[k]=periods[k];
            if(k==0){
                relayActive=HasElement(Upgrade.MechSwarm);
                chainCount=0;
                while(target!=null && chainCount<(relayActive?7:5)){
                    p=EnemyAimPoint(target);
                    linked[chainCount]=target;chain[chainCount++]=p;
                    ElementHit(target,relayActive?24:19);
                    target=null;
                    float best=2.65f*2.65f;
                    foreach(var e in enemies){
                        if(e.Health<=0 || System.Array.IndexOf(linked,e,0,chainCount)>=0)continue;
                        float d=(EnemyAimPoint(e)-p).sqrMagnitude;
                        if(d<best){best=d;target=e;}
                    }
                }
                for(int i=0;i<chainCount;i++){
                    Vector2 start = i==0 ? chain[0]+new Vector2(-1,4) : chain[i-1];
                    Vector2 span = chain[i]-start;
                    ContactAt(start,span,span.magnitude,ContactKind.Link,StormFront);
                }
            }else if(k==2){
                coreActive=HasElement(Upgrade.OrbitRay);
            }else if(k==1){
                frostActive=HasElement(Upgrade.ArcRelay);
                ContactAt(p,Vector2.up,1.5f,ContactKind.IceBurst,FrostFront);
                foreach(var e in enemies)if(e.Health>0 && (EnemyAimPoint(e)-p).sqrMagnitude<=2.25f){
                    ElementHit(e,frostActive?3:12,1);
                    if(!Anchored(e))e.IceTime=.95f;
                }
            }else if(k==4){
                bee=(bee+1)%3;
                ElementHit(target,11);
            }
            PlayBattleSound(k==1?frostImpactClip:k==3?heavyImpactClip:metalImpactClip,ref elementSound,.16f,k==4?.11f:.32f);
        }
        void AnimateElement(int k,float t,float dt)
        {
            var p=centers[k];Color c=hues[k];
            if(k==0 && t<.38f){
                if(relayActive){
                    for(int j=0;j<2;j++)Bolt(BeePoint(j),BeePoint(j+1),1-t/.38f,hues[1]);
                    Bolt(BeePoint(2),chain[0],1-t/.38f,hues[1]);
                }
                if(contactUnsupported) for(int i=0;i<chainCount;i++){
                    Bolt(i==0?chain[0]+new Vector2(-1,4):chain[i-1],chain[i],1-t/.38f,c);
                }
            }
            if(k==1 && frostActive && t>=.68f){
                if(t-dt<.68f){
                    foreach(var e in enemies)
                        if(e.Health>0 && (EnemyAimPoint(e)-p).sqrMagnitude<=2.56f)ElementHit(e,32);
                    for(int j=0;j<6;j++)
                        ContactAt(p,Polar(j*1.0472f+.12f*Mathf.Sin(j*7.6f)),1.48f,ContactKind.Link,FrostFront);
                }
                if(t<1.06f && contactUnsupported){
                    float a=1-(t-.68f)/.38f;
                    for(int j=0;j<6;j++)Bolt(p,p+Polar(j*1.0472f)*1.48f,a,hues[1]);
                    Halo(p,(1-a)*1.65f,.055f,Fade(Color.white,a));
                }
            }
            if(k==1 && t<1.15f){
                float u=Mathf.Min(1,t*3.5f),a=Mathf.Clamp01((1.15f-t)*3);
                Halo(p,1.5f*u,1.5f*u,Fade(c,.075f*a));
                for(int j=0;j<9;j++){
                    float phase=j*.69813f+.08f*Mathf.Sin(j*3.9f);
                    float facet=.5f+.5f*Mathf.Sin(j*7.2f);
                    Halo(p,1.5f*u,.016f+.017f*facet,Fade(c,a*(.43f+.39f*facet)),phase,.055f+.032f*facet);
                    var dir=Polar(phase);
                    Prism(p+dir*(1.42f*u),Polar(phase+.27f)*(.08f+.14f*facet)*a,c);
                }
            }
            if(k==2 && coreActive && t>=1.23f && t<1.98f){
                float f=Mathf.Clamp01(1-Mathf.Abs(t-1.48f)*2);
                var sky=new Vector2(p.x,8);
                Stroke(p,sky,.95f*f,Fade(hues[2],.35f));
                Stroke(p,sky,.49f*f,hues[3]);
                Stroke(p,sky,.28f*f,Color.white);
                Halo(p,1.65f*(1-f),.06f,hues[3],0,1,.64f);
            }
            if(k==2 && t<1.8f){
                float r=Mathf.Sin(Mathf.PI*t/1.8f);
                if(t<1.45f){
                    foreach(var e in enemies){
                        var d=p-EnemyAimPoint(e);
                        if(!Anchored(e) && d.sqrMagnitude<4.41f){
                            e.Position+=Vector2.ClampMagnitude(d,dt*1.65f);
                            e.Position.x=e.TerrainX(e.Position.x);
                            e.Position.y=Mathf.Max(EnemyStopY(e),e.Position.y);
                        }
                    }
                }
                if(t>=1.45f && t-dt<1.45f)
                    foreach(var e in enemies)if(e.Health>0 && (EnemyAimPoint(e)-p).sqrMagnitude<2.25f)ElementHit(e,coreActive?74:32);
                Halo(p,.48f*r,.48f*r,new Color32(29,10,58,228));
                Halo(p,.5f*r,.055f*r,c);
                for(int j=0;j<4;j++){
                    float angle=j*1.57f+t*6;
                    for(int l=1;l<=24;l++){
                        float x=l/24f;
                        Stroke(p+Polar(angle-x*2)*r*(.42f+x),p+Polar(angle-x*2+.085f)*r*(.38f+x),
                            r*(.104f-.09f*x),Fade(c,1-x*.88f));
                    }
                }
                if(t>=1.45f)Halo(p,(t-1.45f)*5,.07f,Fade(c,r*2));
            }
            if(k==3 && t<1.65f){
                if(t<.35f){
                    Halo(p,.82f-t,.035f,c);
                    for(int i=0;i<4;i++)Prism(p+Polar(i*1.57f)*.6f,Polar(i*1.57f)*.13f,c);
                }else{
                    p.x+=Mathf.Lerp(-1.65f,1.65f,(t-.35f)/1.3f);
                    var sky=new Vector2(p.x,8);
                    Stroke(p,sky,.66f,Fade(c,.2f));Stroke(p,sky,.26f,c);
                    Stroke(p,sky,.115f,Color.white);
                    Halo(p,.48f,.09f,c,t,1,.5f);
                    for(int j=0;j<9;j++)Prism(p+Polar(j*2.4f)*Mathf.Repeat(t*2+j*.3f,.65f),Polar(j*2.4f)*.085f,c);
                    foreach(var e in enemies)if(e.Health>0 && (EnemyAimPoint(e)-p).sqrMagnitude<.46f)ElementHit(e,dt*96);
                }
            }
            if(k==4){
                for(int j=0;j<3;j++){
                    var b=BeePoint(j);
                    DrawWorkerBee(j,b);
                    if(bee==j && t<.17f){
                        Stroke(b,p,.048f,Fade(c,1-t/.17f));
                        Prism(Vector2.Lerp(b,p,t/.17f),(p-b).normalized*.17f,Color.white);
                    }
                }
            }
        }
        void AdvanceElements(float dt)
        {
            if(!FormationReady){if(elementMesh)elementMesh.Clear();return;}
            bool active=false;
            for(int i=0;i<5;i++)active|=upgradeRanks[(int)Upgrade.ArcRelay+i]>0;
            if(!active)return;
            elementClock+=dt;ev.Clear();ei.Clear();ec.Clear();
            for(int k=0;k<5;k++){
                if(upgradeRanks[(int)Upgrade.ArcRelay+k]==0)continue;
                cooldowns[k]=Mathf.Max(0,cooldowns[k]-dt);
                if(cooldowns[k]<=0){
                    Enemy target=null;
                    foreach(var e in enemies)
                        if(e.Health>0 && EnemyAimPoint(e).y<5.35f && (target==null || e.Position.y<target.Position.y))target=e;
                    if(target!=null)CastElement(k,target);
                }
                AnimateElement(k,periods[k]-cooldowns[k],dt);
            }
            foreach(var e in enemies)if(e.IceTime>0){
                var p=EnemyAimPoint(e);
                Halo(p,.31f,.10f,Fade(hues[1],.22f),3.14f,.5f,.68f);
                for(int i=-1;i<=1;i++)Prism(p+new Vector2(i*.19f,-.16f),new Vector2(i*.07f,.2f),hues[1]);
            }
            RemoveDefeatedEnemies();
            if(!elementMesh){
                var go=new GameObject("Field support");
                go.transform.SetParent(transform,false);
                elementMesh=new Mesh();elementMesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=elementMesh;
                var mr=go.AddComponent<MeshRenderer>();
                elementMaterial=new Material(Shader.Find("Sprites/Default"));
                mr.sharedMaterial=elementMaterial;mr.sortingOrder=13;
            }
            elementMesh.Clear();
            elementMesh.SetVertices(ev);elementMesh.SetColors(ec);elementMesh.SetTriangles(ei,0);
        }
    }
}
