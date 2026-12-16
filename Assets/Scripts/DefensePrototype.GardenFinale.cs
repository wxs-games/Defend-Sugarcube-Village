using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        enum Trick { Rush, Brood, Hail, Shell, Sap, Volley }
        static readonly string[] FinaleText={"蓄力冲锋","虫群增援","碎冰落下","糖霜护盾","吸收回复","方糖连击"};
        static readonly int[] FinaleIcons={9,5,18,4,1,17};
        Enemy finaleLeader;
        Trick currentTrick;
        float trickTime, shell, exposed, sapGain;
        int trickCount, volleyHits;
        const float Windup=1.15f;
        void BeginFinale(Enemy boss)
        {
            finaleLeader=boss;
            trickTime=-1.65f;
            shell=exposed=sapGain=0;
            trickCount=volleyHits=0;
            currentTrick=(Trick)(stageIndex/ChapterSize);
        }

        float FinaleStride => trickTime<0 ? 1 :
            currentTrick==Trick.Rush ? (trickTime<Windup?.19f:trickTime<Windup+.78f?4.25f:1) :
            currentTrick==Trick.Shell && shell>0?.58f:1;

        float FinaleHit(float damage)
        {
            if(shell>0)
            {
                float absorbed=Mathf.Min(shell,damage);
                shell-=absorbed;
                if(shell<=0) exposed=1.6f;
                return damage-absorbed;
            }
            return exposed>0 ? damage*1.32f : damage;
        }

        void AdvanceFinale(float dt)
        {
            var boss=finaleLeader;
            if(boss.Health<=0 || boss.IceTime>0 || !Attackable(boss)) return;
            exposed=Mathf.Max(0,exposed-dt);
            float before=trickTime;
            trickTime+=dt;
            if(trickTime<0) return;
            if(before<0)
            {
                currentTrick=stageIndex/ChapterSize==5 && trickCount%2==1 ? Trick.Rush : (Trick)(stageIndex/ChapterSize);
                volleyHits=0;
                if(!AudioListener.pause) PlayUiSound(UiSound.IncomingWarning);
            }
            float age=trickTime-Windup;
            if(age<0) return;
            if(before<Windup)
            {
                trickCount++;
                switch(currentTrick)
                {
                    case Trick.Brood:
                        float band=transform.InverseTransformPoint(spawnBand.position).y;
                        for(int side=-1;side<=1;side+=2)
                            SpawnEnemy(EnemyType.Runner,new Vector2(side*1.86f,Mathf.Clamp(boss.Position.y+.75f,1.4f,5.9f)-band));
                        break;
                    case Trick.Shell:
                        shell=boss.MaxHealth*.073f;
                        break;
                    case Trick.Sap:
                        // Only living escorts can feed the tree. No kill or XP for draining them.
                        sapGain=0;
                        foreach(var e in enemies)
                        {
                            if(e==boss || e.Health<=1 || Anchored(e) || (e.Position-boss.Position).sqrMagnitude>10.24f)continue;
                            float take=Mathf.Min(e.Health*.45f,boss.MaxHealth*.045f-sapGain);
                            e.Health-=take;
                            sapGain+=take;
                            if(sapGain>=boss.MaxHealth*.045f)break;
                        }
                        boss.Health=Mathf.Min(boss.MaxHealth,boss.Health+sapGain);
                        break;
                }
                GardenSound(currentTrick switch {Trick.Brood=>1,Trick.Sap=>2,Trick.Hail=>3,Trick.Rush=>4,_=>6});
            }
            if(currentTrick==Trick.Hail || currentTrick==Trick.Volley)
            {
                bool ice=currentTrick==Trick.Hail;
                while(volleyHits<(ice?3:2) && age>=.69f+volleyHits*.27f)
                {
                    StrikeGate(ice?2f:3.25f);
                    NotifyGateContact(VolleyX(volleyHits));
                    GardenSound(6);
                    volleyHits++;
                }
            }
            if(age>=2.45f) shell=0;
            if(age>=2.65f) trickTime=stageIndex/ChapterSize==5?-2.1f:-3.5f;
        }

        float VolleyX(int n)=>currentTrick==Trick.Hail?(n-1)*1.38f:(n==0?-1.22f:1.22f);

        void DrawFinale()
        {
            if(trickTime<0 || !Attackable(finaleLeader))return;
            var p=FieldPixel(EnemyAimPoint(finaleLeader));
            int id=(int)currentTrick;
            float age=trickTime-Windup;
            float size=finaleLeader.BugWidth*LayoutHeight/(2*PortraitCameraSize);
            if(age<.25f || shell>0 || exposed>0)
            {
                PrepareRooms();
                var box=new Rect(Mathf.Clamp(p.x-59,8,414),Mathf.Max(58,p.y-size*.44f-36),118,29);
                GardenBox(box,Pine,9);
                Emblem(FinaleIcons[id],box.position+new Vector2(16,15),22);
                int old=roomLight.fontSize;
                roomLight.fontSize=16;
                GUI.Label(new Rect(box.x+26,box.y,86,29),exposed>0?"破甲虚弱":FinaleText[id],roomLight);
                roomLight.fontSize=old;
            }
            if(currentTrick==Trick.Rush && age<.8f)
                for(int k=0;k<3;k++)
                    Emblem(9,p+Vector2.up*(size*.27f+k*23+Mathf.Repeat(65*trickTime,23)),29,180,.87f-k*.2f);
            if(currentTrick==Trick.Shell && shell>0)
                for(int s=-1;s<=1;s+=2) Emblem(4,p+new Vector2(s*size*.26f,size*.13f),size*.23f,-s*19,.92f);
            if(currentTrick==Trick.Brood && age<.55f)
                for(int s=-1;s<=1;s+=2)
                    for(int k=0;k<3;k++) Emblem(5,p+new Vector2(s*(size*.34f+13*k),-8*Mathf.Sin(trickTime*7+k)),22,s*50);
            if(currentTrick==Trick.Sap && age<0)
                foreach(var e in enemies)
                    if(e.Health>1 && !Anchored(e) && (e.Position-finaleLeader.Position).sqrMagnitude<=10.24f)
                        Emblem(1,Flight(FieldPixel(EnemyAimPoint(e)),p,trickTime/Windup,38),23,trickTime*235);
            if(currentTrick==Trick.Sap && sapGain>0 && age>=0 && age<.8f)
                Emblem(6,p-Vector2.up*(size*.24f+age*77),45,age*70,Vanish(age,.8f));
            if(currentTrick!=Trick.Hail && currentTrick!=Trick.Volley)return;
            bool ice=currentTrick==Trick.Hail;
            for(int k=0;k<(ice?3:2);k++)
            {
                Vector2 to=FieldPixel(new Vector2(VolleyX(k),GateY));
                float t=(age-.27f*k)/.69f;
                if(t<0)Emblem(9,to-Vector2.up*(23+4*Mathf.Sin(14*age)),26,180,.76f);
                else if(t<1)
                {
                    var pos=Flight(p,to,t,ice?120:68);
                    if(ice) Emblem(18,pos,52,180);
                    else FlightTile(2,pos,50,t*320);
                }
                else if(t<1.5f)Emblem(ice?18:17,to,78,0,1-(t-1)*2);
            }
        }
    }
}
