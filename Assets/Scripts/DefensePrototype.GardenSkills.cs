using UnityEngine;
using System.Collections.Generic;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        bool AutoGarden => !WeaponTrialActive && !CampaignCannonComparisonActive
#if UNITY_EDITOR
            && campaignAudit==null && battleReplay==null
#endif
            ;
        enum Bloom { Acorn, Bee, Vine, Dew, Wind, Seed }
        static readonly int[] GardenThresholds={12,32,62,98,138,183,233,288,348,413,483,558,638,723,813};
        static readonly string[] BloomNames={"橡果轰炸","蜂群出击","荆棘绽放","露珠风暴","蒲公英旋风"};
        static readonly string[,] BloomDescriptions={
            {"橡果从天而降，震击附近虫群","三颗橡果依次落下","碎壳溅射，扩大冲击范围","追加第二轮轰炸","金色巨果压轴，引发强震"},
            {"两只蜜蜂追击前排目标","蜂群扩大到四只","追击结束后再发起一次突袭","六只蜜蜂螺旋出击","蜂后带队，八只蜜蜂连续追击"},
            {"一排荆棘破土，缠住小虫","长出五簇荆棘","根系深入，延长缠绕","荆棘向两侧继续蔓延","双排花刺，已有双排伤害再加20%"},
            {"晶莹水滴落下，减慢虫群脚步","水滴增加，覆盖更大范围","寒露停留更久","再降一阵露雨","巨型水珠激起涟漪"},
            {"旋风卷起绒毛，聚拢小虫","旋风吸引范围扩大","风眼持续更久","双股气流增强吸力","花瓣卷入风眼，伤害翻倍"}
        };
        readonly int[] gardenRanks=new int[5], gardenWaveRanks=new int[5], gardenOffer=new int[3];
        readonly float[] bloomWait=new float[5], bloomPeriod={3.9f,3.2f,5f,4.6f,6.1f};
        float gardenDraftDelay,throwClock,throwPeriod,magicTime;
        bool threwSeed,throwLeft,turningThrow;
        // Seed is the basic throw, never an upgrade card. Use it as the uncommitted state.
        Bloom gardenFocus=Bloom.Seed,waveFocus=Bloom.Seed;
        bool FocusDraft => stageIndex>=2 && battleCardLevel==3 && gardenFocus==Bloom.Seed;
        static readonly string[] FocusNames={"落果连击","蜂群追猎","荆棘防线"};
        static readonly string[] FocusRoles={"成群小虫","重甲与首领","快速虫群"};
        static readonly string[] FocusEffects={"追加一颗橡果，落向虫群最集中的地方","两只追击蜂从两侧追击强敌","荆棘破土后，沿前线再生花刺"};
        static readonly string[] FocusHigh={"橡果 4 级 · 巨果扩大冲击范围","蜂群 4 级 · 追击蜂增加到四只","荆棘 4 级 · 再生花刺覆盖前线"};

        int FocusPlan()
        {
            var route=RouteForWave();
            return (int)route.first;
        }

        readonly struct GardenLink
        {
            public readonly Bloom first,second;
            public readonly int a,b;
            public readonly string effect;
            public GardenLink(Bloom first,int a,Bloom second,int b,string effect)
            {
                this.first=first; this.a=a; this.second=second; this.b=b; this.effect=effect;
            }
            public bool Has(int k) => k==(int)first || k==(int)second;
            public int Missing(int[] ranks,int pick=-1) =>
                Mathf.Max(0,a-ranks[(int)first]-(pick==(int)first?1:0))+
                Mathf.Max(0,b-ranks[(int)second]-(pick==(int)second?1:0));
        }
        static readonly GardenLink Roots=new GardenLink(Bloom.Vine,1,Bloom.Dew,1,"荆棘长出第二排");
        static readonly GardenLink Harvest=new GardenLink(Bloom.Acorn,2,Bloom.Wind,1,"风眼落下两颗橡果");
        static readonly GardenLink Nectar=new GardenLink(Bloom.Bee,2,Bloom.Dew,2,"露雨引来两只追击蜂");
        static readonly string[] ShortBloom={"橡果","蜂群","荆棘","露珠","旋风"};
        bool Overgrowth => Roots.Missing(gardenRanks)==0;

        // Use the same preview for the cards, the field guide and the editor policy test.
        GardenLink RouteForWave()
        {
            if(Wave==CurrentStage.Waves) return Nectar;
            return CurrentStage.Pattern switch {
                EnemyPattern.Runners=>Roots, EnemyPattern.Armor=>Nectar,
                EnemyPattern.Surges when Wave%2==0=>Roots, _=>Harvest
            };
        }

        GardenLink CardLink(int k)
        {
            if(k==(int)Bloom.Acorn || k==(int)Bloom.Wind) return Harvest;
            if(k==(int)Bloom.Bee) return Nectar;
            if(k==(int)Bloom.Vine) return Roots;
            if(gardenFocus==Bloom.Bee && Nectar.Missing(gardenRanks,k)<Nectar.Missing(gardenRanks)) return Nectar;
            if(gardenFocus==Bloom.Vine && Roots.Missing(gardenRanks,k)<Roots.Missing(gardenRanks)) return Roots;
            if(Roots.Missing(gardenRanks)==1 && gardenRanks[(int)Bloom.Vine]>0) return Roots;
            if(Nectar.Missing(gardenRanks)==1 || Overgrowth || RouteForWave().first==Bloom.Bee) return Nectar;
            return Roots;
        }

        string CardGuide(int k)
        {
            var link=CardLink(k);
            if(link.Missing(gardenRanks)==0) return "已联动 · "+link.effect;
            if(link.Missing(gardenRanks,k)==0) return "选后联动 · "+link.effect;
            int x=(int)link.first,y=(int)link.second;
            return $"联动需要  {ShortBloom[x]} {Mathf.Min(gardenRanks[x],link.a)}/{link.a}  +  {ShortBloom[y]} {Mathf.Min(gardenRanks[y],link.b)}/{link.b}";
        }

        int GardenPlan()
        {
            if(FocusDraft) return FocusPlan();
            var route=RouteForWave();
            int best=0,score=-1;
            for(int i=0;i<3;i++)
            {
                int k=gardenOffer[i],rank=gardenRanks[k];
                var link=CardLink(k);
                int value=rank==0?6:rank==1?4:2;
                if(route.Has(k) && route.Missing(gardenRanks,k)<route.Missing(gardenRanks)) value+=10;
                if(link.Missing(gardenRanks)>0 && link.Missing(gardenRanks,k)==0) value+=7;
                if(k==(int)Bloom.Bee || k==(int)Bloom.Acorn) value+=Wave==CurrentStage.Waves?5:2;
                if(gardenFocus!=Bloom.Seed)
                {
                    // Commit to the selected pair. Do not chase every unlocked link at the expense of level four.
                    var pair=CardLink((int)gardenFocus);
                    if(k==(int)gardenFocus) value=rank<4?42:23;
                    else if(pair.Has(k)) value=pair.Missing(gardenRanks,k)<pair.Missing(gardenRanks)?32:rank<3?19:9;
                    else if(rank>0 && rank<4) value+=4;
                }
                if(value>score){ score=value;best=i; }
            }
            return best;
        }

        string GardenAdvice()
        {
            int k=gardenOffer[GardenPlan()];
            var link=CardLink(k);
            if(k==(int)gardenFocus && gardenRanks[k]==3) return FocusHigh[k];
            if(link.Missing(gardenRanks)>0 && link.Missing(gardenRanks,k)==0)
                return "选择"+ShortBloom[k]+" · "+link.effect;
            var route=RouteForWave();
            if(route.Has(k) && route.Missing(gardenRanks,k)<route.Missing(gardenRanks))
            {
                string danger=route.first==Bloom.Bee ? (Wave==CurrentStage.Waves?"首领来袭":"重甲虫群") :
                    route.first==Bloom.Vine?"快速虫群":"虫群集结";
                string plan=route.first==Bloom.Bee?"蜂群配露珠追击强敌":
                    route.first==Bloom.Vine?"露珠配荆棘拦路":"旋风配橡果集中清场";
                return danger+" · "+plan;
            }
            string action=(Bloom)k switch {
                Bloom.Bee=>"追击前排，补足伤害",
                Bloom.Acorn=>"集中轰炸成群的小虫",
                Bloom.Vine=>"缠住前排小虫",
                Bloom.Dew=>"减慢虫群脚步",
                _=>"聚拢小虫，集中清场"
            };
            return (gardenRanks[k]>0?"强化":"补上")+ShortBloom[k]+" · "+action;
        }

        Enemy StrongestVisible(Enemy front)
        {
            Enemy strongest=front;
            foreach(var e in enemies)
                if(e.Health>strongest.Health && e.Position.y<=PortraitCameraSize-.2f && e.Type!=EnemyType.BuildCarrier) strongest=e;
            return strongest;
        }

        void NectarChase(Enemy front,Vector2 point)
        {
            Enemy strongest=StrongestVisible(front);
            for(int i=0;i<2;i++)
                AddBloom(Bloom.Bee,gardenRanks[(int)Bloom.Bee],i,point+new Vector2(i==0?-1.2f:1.2f,1.4f),
                    EnemyAimPoint(strongest),.45f+.14f*i,.48f,.55f,.23f,strongest);
        }
        readonly List<Blossom> blossoms=new List<Blossom>(48);
        struct Blossom
        {
            public Bloom kind;
            public Vector2 start,point;
            public float age,flight,radius,life,nextTick;
            public int rank,index;
            public Enemy target;
            public bool landed,followup;
        }

        void ClearGardenCasts()
        {
            blossoms.Clear();
            System.Array.Clear(bloomWait,0,bloomWait.Length);
            gardenDraftDelay=throwClock=magicTime=readyTime=0;
            throwPeriod=.5f;
            turningThrow=threwSeed=throwLeft=false;
        }

        void OfferGardenDraft()
        {
            // Card four always grants one real skill level, even with no previous investment.
            if(FocusDraft)
            {
                for(int i=0;i<3;i++) gardenOffer[i]=i;
                state=RunState.Choosing;
                PlayUiSound(UiSound.UpgradeOffer);
                return;
            }
            int count=0;
            for(int k=0;k<gardenRanks.Length;k++)
            {
                if(gardenRanks[k]>=5) continue;
                ++count;
#if UNITY_EDITOR
                int slot=draftRandom?.Next(count) ?? Random.Range(0,count);
#else
                int slot=Random.Range(0,count);
#endif
                if(slot>=3) continue;
                if(count<=3) gardenOffer[count-1]=gardenOffer[slot];
                gardenOffer[slot]=k;
            }
            state=RunState.Choosing;
            PlayUiSound(UiSound.UpgradeOffer);
        }

        void PickGardenSkill(int index)
        {
            if(state!=RunState.Choosing || index<0 || index>=3) return;
            int k=gardenOffer[index];
            if(gardenRanks[k]>=5) return;
            if(FocusDraft) gardenFocus=(Bloom)k;
            gardenRanks[k]++;
            bloomWait[k]=.14f;
            gardenDraftDelay=3.4f;
            PlayUiSound(UiSound.UpgradeConfirm);
            FinishBuildChoice();
        }

        Enemy GardenTarget(Vector2 from,int offset=0)
        {
            Enemy best=null;
            float score=float.MaxValue;
            for(int i=0;i<enemies.Count;i++)
            {
                var e=enemies[(i+offset)%enemies.Count];
                if(e.Health<=0 || e.Position.y>PortraitCameraSize-.2f) continue;
                float d=e.Position.y-EnemyStopY(e)+.18f*Mathf.Abs(e.Position.x-from.x);
                if(d>=score) continue;
                best=e;score=d;
            }
            return best;
        }

        void AddBloom(Bloom kind,int rank,int index,Vector2 start,Vector2 point,float delay,float flight,float radius,float linger,Enemy target=null,bool followup=false)
        {
            blossoms.Add(new Blossom{kind=kind,rank=rank,index=index,start=start,point=point,age=-delay,flight=flight,
                radius=radius,life=flight+linger,nextTick=flight,target=target,followup=followup});
        }

        Vector2 OrchardPoint(Vector2 fallback)
        {
            // Count neighbours at cast time only. Prefer the original front in a tie.
            int most=1;
            foreach(var e in enemies)
            {
                if(e.Health<=0 || e.Type==EnemyType.BuildCarrier || e.Position.y>PortraitCameraSize-.2f) continue;
                Vector2 centre=EnemyAimPoint(e);
                int nearby=0;
                foreach(var other in enemies)
                    if(other.Health>0 && (other.Position-e.Position).sqrMagnitude<=1.6f) nearby++;
                if(nearby<=most) continue;
                most=nearby;
                fallback=new Vector2(Mathf.Clamp(centre.x,-2.65f,2.65f),Mathf.Max(EnemyStopY(e),centre.y-e.Speed*.65f));
            }
            return fallback;
        }

        void CastBloom(Bloom kind,int rank,Enemy target)
        {
            Vector2 p=EnemyAimPoint(target);
            p.y=Mathf.Max(EnemyStopY(target),p.y-target.Speed*.38f);
            p.x=Mathf.Clamp(p.x,-2.25f,2.25f);
            float side=p.x>0?-1:1;
            switch(kind)
            {
                case Bloom.Acorn:
                    int count=rank==1?1:rank>=4?6:3;
                    for(int i=0;i<count;i++)
                    {
                        var spot=p+new Vector2(side*(i%3)*.85f,.23f*(i%3));
                        bool giant=rank==5 && i==count-1;
                        AddBloom(kind,rank,i,spot+new Vector2(-.55f,4.3f),spot,i*.135f,.44f,giant?2.15f:rank>=3?1.43f:1.08f,.42f,followup:i>=3);
                    }
                    if(gardenFocus==Bloom.Acorn)
                    {
                        var cluster=OrchardPoint(p);
                        AddBloom(kind,rank,count,cluster+new Vector2(side*1.55f,4.8f),cluster,.32f,.52f,rank>=4?2.06f:1.28f,.42f,followup:true);
                    }
                    break;
                case Bloom.Bee:
                    int bees=rank==1?2:rank==5?8:rank==4?6:4;
                    for(int i=0;i<bees*(rank>=3?2:1);i++)
                    {
                        var origin=new Vector2((i%2==0?-1:1)*(1.15f+i%3*.45f),GateY+.12f);
                        AddBloom(kind,rank,i,origin,p,i*.088f,.57f+.04f*(i%3),.55f,.23f,followup:i>=bees);
                    }
                    if(gardenFocus==Bloom.Bee)
                    {
                        Enemy prey=StrongestVisible(target);
                        for(int i=0;i<(rank>=4?4:2);i++)
                        {
                            Vector2 aim=EnemyAimPoint(prey);
                            var start=new Vector2(i%2==0?-3.55f:3.55f,aim.y+.9f);
                            AddBloom(kind,rank,i,start,aim,.12f+i*.13f,.46f,.46f,.23f,prey,true);
                        }
                    }
                    break;
                case Bloom.Vine:
                    int length=rank==1?3:rank>=4?7:5;
                    for(int i=0;i<length;i++)
                    {
                        float dx=(i%2==0?-1:1)*((i+1)/2)*.72f;
                        Vector2 pos=p+new Vector2(dx,.12f*Mathf.Abs(dx));
                        if(Mathf.Abs(pos.x)>3.1f) continue;
                        AddBloom(kind,rank,i,pos,pos,i*.047f,.24f,.81f,.91f);
                        if(rank==5 || Overgrowth) AddBloom(kind,rank,i,pos,pos+Vector2.up*1.12f,.36f+i*.045f,.24f,.92f,.95f);
                    }
                    if(gardenFocus==Bloom.Vine)
                    {
                        int reach=rank>=4?3:2;
                        float middle=rank>=4?0:Mathf.Clamp(p.x,-1.05f,1.05f);
                        for(int i=-reach;i<=reach;i++)
                        {
                            Vector2 root=new Vector2(middle+i*.94f,Mathf.Max(GateY+.35f,p.y-.36f));
                            AddBloom(kind,rank,i+reach,root,root,1.06f+Mathf.Abs(i)*.075f,.24f,.82f,.96f);
                        }
                    }
                    break;
                case Bloom.Dew:
                    int drops=rank==1?5:rank>=4?16:8;
                    for(int i=0;i<drops;i++)
                    {
                        Vector2 pos=p+Polar(i*2.4f)*(.52f*Mathf.Sqrt(i%8));
                        pos.x=Mathf.Clamp(pos.x,-2.92f,2.92f);
                        pos.y=Mathf.Max(pos.y,GateY+.38f);
                        AddBloom(kind,rank,i,pos+Vector2.up*2.3f,pos,i*.065f,.41f,rank==5 && i==15?2.15f:.84f,.39f);
                    }
                    if(Nectar.Missing(gardenRanks)==0) NectarChase(target,p);
                    break;
                case Bloom.Wind:
                    AddBloom(kind,rank,0,p,p,0,.17f,rank>=2?2.25f:1.72f,rank>=3?2.65f:1.85f);
                    if(Harvest.Missing(gardenRanks)==0)
                        for(int i=0;i<2;i++)
                            AddBloom(Bloom.Acorn,gardenRanks[(int)Bloom.Acorn],i,p+new Vector2(i==0?-1:1,4.3f),p,.46f+i*.48f,.44f,1.08f,.42f);
                    break;
            }
            GardenSound((int)kind);
        }

        void AdvanceGardenCombat(float dt)
        {
            magicTime+=dt;
            gardenDraftDelay-=dt;
            var front=GardenTarget(Vector2.zero);
            readyTime=throwClock==0 && front==null ? Mathf.Repeat(readyTime+dt,2f) : 0;
            if(throwClock>0 || front!=null)
            {
                if(throwClock==0)
                {
                    // Latch one take per attack. Ignore tiny changes near the centre line.
                    bool faceLeft=Mathf.Abs(front.Position.x)<.18f ? throwLeft : front.Position.x<0;
                    turningThrow=faceLeft!=throwLeft;
                    throwLeft=faceLeft;
                    throwPeriod=.49f*EquipmentIntervalMultiplier(PrecisionCannon)/(Deployed(BaseSite.Post)?1.12f:1);
                }
                throwClock+=dt;
                if(!threwSeed && throwClock>=throwPeriod*.42f && front!=null && throwClock-dt<throwPeriod*.42f)
                {
                    threwSeed=true;
                    var palm=ReleasePoint();
                    AddBloom(Bloom.Seed,1,0,palm,EnemyAimPoint(front),dt,.14f+.022f*(front.Position.y-GateY),gardenPace!=null?gardenCurve.radius:1.04f,.26f,front);
                    GardenSound(5);
                }
                if(throwClock>=throwPeriod){throwClock=0;turningThrow=threwSeed=false;}
            }
            for(int k=0;k<5;k++)
            {
                if(gardenRanks[k]==0 || (bloomWait[k]-=dt)>0 || front==null) continue;
                CastBloom((Bloom)k,gardenRanks[k],front);
                bloomWait[k]=bloomPeriod[k]-.18f*(gardenRanks[k]-1);
            }
            for(int i=blossoms.Count-1;i>=0;i--)
            {
                Blossom b=blossoms[i];
                b.age+=dt;
                if(b.age<0){blossoms[i]=b;continue;}
                if(!b.landed && (b.kind==Bloom.Bee || b.kind==Bloom.Seed))
                {
                    if(b.target==null || b.target.Health<=0 || !b.target.Body.gameObject.activeSelf)
                        b.target=GardenTarget(b.start,b.index);
                    if(b.target!=null) b.point=EnemyAimPoint(b.target);
                }
                if(b.age>=b.flight && (!b.landed || b.kind==Bloom.Wind))
                {
                    if(!b.landed && b.kind==Bloom.Acorn)
                    {
                        GardenSound(6);
                        KickImpactCamera(Vector2.down,b.radius*.019f,.14f);
                    }
                    b.landed=true;
                    bool hit=b.age>=b.nextTick;
                    if(hit) b.nextTick+=.26f;
                    foreach(var e in enemies)
                    {
                        if(e.Health<=0) continue;
                        Vector2 v=b.point-EnemyAimPoint(e);
                        if(v.sqrMagnitude>b.radius*b.radius) continue;
                        if(b.kind==Bloom.Wind && !Anchored(e))
                        {
                            var pos=Vector2.MoveTowards(e.Position,b.point,dt*(b.rank>=4?2.5f:1.5f));
                            pos.y=Mathf.Max(pos.y,EnemyStopY(e));
                            pos.x=e.TerrainX(pos.x);
                            e.Position=pos;
                        }
                        if(!hit) continue;
                        if(b.kind==Bloom.Vine && !Anchored(e))
                        {
                            if(e.BriarTime<=0) e.BriarAge=0;
                            e.BriarTime=Mathf.Max(e.BriarTime,b.rank>=3?1.65f:.94f);
                            e.IceTime=Mathf.Max(e.IceTime,e.BriarTime);
                        }
                        if(b.kind==Bloom.Dew) e.SlowTime=e.FrostTintTime=Mathf.Max(e.SlowTime,b.rank>=3?3.4f:2.1f);
                        float damage=b.kind switch {
                            Bloom.Seed=>25f, Bloom.Acorn=>b.radius>2?84:32+4*b.rank, Bloom.Bee=>15+2*b.rank,
                            Bloom.Vine=>14+3*b.rank, Bloom.Dew=>7+2*b.rank, _=>b.rank==5?10:5 };
                        // Gate the balance changes behind the stage-three unlock. Preserve the first strike.
                        if(gardenFocus!=Bloom.Seed && gardenPace!=null)
                        {
                            if(b.followup) damage*=b.kind==Bloom.Bee?gardenCurve.beeEcho:gardenCurve.fruitEcho;
                            if(gardenFocus==Bloom.Vine && b.kind==Bloom.Vine && (e.Type is EnemyType.Boss or EnemyType.Colossus))
                                damage*=gardenCurve.rootBoss;
                        }
                        if(b.kind==Bloom.Vine && b.rank==5 && Overgrowth) damage*=1.2f;
                        if(gardenPace!=null) damage*=gardenCurve.power[(int)b.kind];
                        if (b.kind==Bloom.Seed) PlayHull();
                        DamageEnemy(e,damage*WeaponDamageScale(PrecisionCannon),0,Vector2.up,b.kind==Bloom.Acorn?.6f:.2f);
                    }
                }
                if(b.age>=b.life) blossoms.RemoveAt(i); else blossoms[i]=b;
            }
            RemoveDefeatedEnemies();
        }
    }
}
