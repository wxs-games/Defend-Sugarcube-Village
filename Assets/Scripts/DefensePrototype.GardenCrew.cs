using System.Collections.Generic;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // Indexed by the stable BaseSite save ids, never by screen slot.
        static readonly float[] CrewPeriod={2.65f,2.48f,1.89f,3.05f,2.21f,2.72f,2.28f};
        static readonly float[] CrewCooldown={12,8,6,11,9,8,9.5f};
        static readonly float[] CrewFirst={4.8f,3.6f,4.45f,5.55f,3.1f,8,6.65f};
        static readonly float[] CrewRate={29,26,39,23,34,27,32};
        static readonly float[] CrewFlight={.53f,.31f,.18f,.62f,.24f,.49f,.48f};
        static readonly float[] CrewForce={6,8,4,11,9,6,7};
        static readonly string[] CrewShort={"集结","连锁","重拳","壁垒","穿透","藤蔓","回旋"};
        static readonly string[] CrewSkills={"萤火集结","火花连锁","重拳击退","方糖壁垒","尖叶穿透","藤蔓修补","纸翼回旋"};
        readonly AudioClip[] crewSounds=new AudioClip[14];
        struct CrewState
        {
            public float ready,special,rate;
            public bool skill;
            public Vector2 origin;
        }
        struct CrewShot
        {
            public BaseSite site;
            public Enemy target;
            public Vector2 point,from;
            public float start,duration,power;
            public bool skill,hit;
            public int sequence;
        }
        readonly CrewState[] crewStates=new CrewState[7];
        readonly List<CrewShot> crewShots=new List<CrewShot>(40);
        float crewShield,shieldEnd,rallyEnd,markEnd;
        Enemy markedBug;
#if UNITY_EDITOR
        int crewHits,crewSkills,crewCues;
        readonly float[] crewTotals=new float[7];
#endif
        void PrepareCrew()
        {
            crewShots.Clear();
            crewShield=shieldEnd=rallyEnd=markEnd=0;
            markedBug=null;
#if UNITY_EDITOR
            crewHits=crewSkills=crewCues=0;
            System.Array.Clear(crewTotals,0,7);
#endif
            int slot=0;
            foreach(var site in JoinOrder)
            {
                int id=(int)site;
                crewStates[id]=default;
                if(!Deployed(site))continue;
                float x=SlotPixel(slot);
                crewStates[id]=new CrewState{ready=.53f+slot*.36f,special=CrewFirst[id],rate=CrewRate[id],
                    origin=new Vector2((x-270)*2*PortraitCameraSize/LayoutHeight,GateY-1.25f)};
                slot++;
                for(int k=id;k<14;k+=7)
                {
                    if(!crewSounds[k]) crewSounds[k]=Resources.Load<AudioClip>("MiniGarden/CrewCue"+k);
                    AudioReady(crewSounds[k]);
                }
            }
        }

        static float SlotPixel(int slot)=>(slot%2==0 ? 152+slot/2*195 : 758-slot/2*195)*540f/910;
        void CrewSound(int cue)
        {
            if(!battleAudio || AudioListener.pause || !AudioReady(crewSounds[cue]))return;
            float gain=cue>=7?.49f:.28f;
            battleAudio.PlayOneShot(crewSounds[cue],gain);
#if UNITY_EDITOR
            crewCues|=1<<cue;
            TraceSound(crewSounds[cue],gain);
#endif
        }

        void StrikeGate(float amount)
        {
            if(crewShield>0 && shieldEnd>guardClock && Deployed(BaseSite.Storage))
            {
                float absorbed=Mathf.Min(amount,crewShield);
                crewShield-=absorbed;
                amount-=absorbed;
            }
            integrity=Mathf.Max(0,integrity-amount);
        }

        static bool Attackable(Enemy e)=>e!=null && e.Health>0 && e.Type!=EnemyType.BuildCarrier &&
            e.Position.y<PortraitCameraSize-.22f && e.Body && e.Body.gameObject.activeSelf;
        Enemy CrewTarget(BaseSite site,bool skill,Enemy skip=null,Enemy other=null,Vector2? chain=null)
        {
            float best=float.MaxValue;
            Enemy pick=null;
            foreach(var e in enemies)
            {
                if(!Attackable(e) || e==skip || e==other)continue;
                float d=e.Position.y-EnemyStopY(e);
                if(chain.HasValue)
                {
                    d=(EnemyAimPoint(e)-chain.Value).sqrMagnitude;
                    if(d>6.25f)continue;
                }
                else
                {
                    if(site==BaseSite.Lookout)d-=Anchored(e)?30:Mathf.Min(4,e.Health*.013f);
                    if(site==BaseSite.Crops && IsFastEnemy(e.Type))d-=1.9f;
                    if(site==BaseSite.Command && e.Health<14)d-=1.4f;
                    if(site==BaseSite.Training && skill && !Anchored(e))d-=1.2f;
                    if(site==BaseSite.Post)d+=.16f*Mathf.Abs(e.Position.x-crewStates[(int)site].origin.x);
                }
                if(d<best){pick=e;best=d;}
            }
            return pick;
        }

        void SendCrewShot(BaseSite site,Enemy target,bool skill,int n=0,float delay=0,Vector2? from=null)
        {
            int id=(int)site;
            bool chain=from.HasValue;
            float power=CrewForce[id]*(skill?site switch {
                BaseSite.Salvage=>1.72f,BaseSite.Training=>4.1f,BaseSite.Lookout=>2.05f,
                BaseSite.Post=>.93f,BaseSite.Crops=>1.35f,_=>1f
            }:1f);
            crewShots.Add(new CrewShot{site=site,target=target,skill=skill,sequence=n,
                start=guardClock+delay,duration=chain?.126f:CrewFlight[id],point=EnemyAimPoint(target),
                power=power,from=from??crewStates[id].origin});
        }

        void StartCrewAction(BaseSite site,Enemy target,bool skill)
        {
            int id=(int)site;
            ref var a=ref crewStates[id];
            ref var g=ref guards[id];
            a.skill=skill;
            a.rate=skill?(site==BaseSite.Training?39:30):CrewRate[id];
            float wind=(skill?SpecialRelease:BasicRelease)/a.rate;
            a.ready=guardClock+CrewPeriod[id];
            if(skill)a.special=guardClock+CrewCooldown[id];
            g.action=guardClock;
            g.scan=-10;
            g.nextScan=guardClock+1.27f;
            g.hit=EnemyAimPoint(target);
            g.focus=target;
            if(skill && (site==BaseSite.Command || site==BaseSite.Storage))
            {
                // Timed defensive effects use the same release frame as a throw.
                crewShots.Add(new CrewShot{site=site,skill=true,start=guardClock+wind,duration=.05f,
                    point=new Vector2(0,GateY),from=a.origin});
                return;
            }
            SendCrewShot(site,target,skill,0,wind);
            if(site==BaseSite.Training && !skill)SendCrewShot(site,target,false,1,wind+.14f);
            if(site==BaseSite.Post && skill)
            {
                var b=CrewTarget(site,true,target);
                var c=CrewTarget(site,true,target,b);
                SendCrewShot(site,b??target,true,1,wind+.13f);
                SendCrewShot(site,c??target,true,2,wind+.26f);
            }
        }

        void CrewDamage(CrewShot shot,Enemy e,float factor=1)
        {
            int id=(int)shot.site;
            float before=e.Health;
            DamageEnemy(e,shot.power*factor*gardenCurve.crewPower*(1+stageIndex*.018f),0,Vector2.up,
                shot.skill?.44f:.18f);
#if UNITY_EDITOR
            if(before>e.Health)
            {
                crewTotals[id]+=before-e.Health;
                if(!shot.skill) crewHits|=1<<id;
            }
#endif
        }

        void LandCrewShot(ref CrewShot s)
        {
            int id=(int)s.site;
            if(s.sequence==0)
            {
                CrewSound(id+(s.skill?7:0));
                guards[id].hit=s.point;
#if UNITY_EDITOR
                if(s.skill) crewSkills|=1<<id;
#endif
            }
            if(s.skill && s.site==BaseSite.Command){rallyEnd=guardClock+3.5f;return;}
            if(s.skill && s.site==BaseSite.Storage){crewShield=9;shieldEnd=guardClock+5.5f;return;}
            if(s.skill && s.site==BaseSite.Crops)integrity=Mathf.Min(MaxIntegrity,integrity+3);
            if(!Attackable(s.target))return;
            var e=s.target;
            if(s.skill && s.site==BaseSite.Lookout){markedBug=e;markEnd=guardClock+3.2f;}
            CrewDamage(s,e);
            switch(s.site)
            {
                case BaseSite.Salvage:
                    if(s.skill && s.sequence<3)
                    {
                        Enemy next=CrewTarget(s.site,true,e,null,s.point);
                        if(next!=null)SendCrewShot(s.site,next,true,s.sequence+1,0,s.point);
                    }
                    break;
                case BaseSite.Training:
                    if(s.skill)
                    {
                        if(!Anchored(e)) e.Position=SolidContact(e,e.Position+Vector2.up*.93f);
                        KickImpactCamera(Vector2.up,.042f,.15f);
                    }
                    break;
                case BaseSite.Crops:
                    if(s.skill && !Anchored(e))
                    {
                        e.BriarTime=e.IceTime=Mathf.Max(e.IceTime,1.6f);
                        e.BriarAge=0;
                    }
                    break;
                case BaseSite.Post:
                    if(s.skill && s.sequence<3)
                    {
                        var next=CrewTarget(s.site,false,e)??e;
                        if(Attackable(next))
                        {
                            SendCrewShot(s.site,next,true,s.sequence+3,.05f,s.point);
                            var back=crewShots[crewShots.Count-1];
                            back.duration=.41f;
                            back.power*=.64f;
                            crewShots[crewShots.Count-1]=back;
                        }
                    }
                    break;
            }
            float radius=s.site switch {
                BaseSite.Storage=>.82f,BaseSite.Salvage when !s.skill=>.78f,BaseSite.Crops when s.skill=>1.32f,
                BaseSite.Training when s.skill=>1.12f,_=>0
            };
            bool pierce=s.site==BaseSite.Lookout && s.skill;
            if(!pierce && radius<=0)return;
            var direction=(s.point-s.from).normalized;
            foreach(var f in enemies)
            {
                if(f==e || !Attackable(f))continue;
                Vector2 v=EnemyAimPoint(f)-s.point;
                if(pierce)
                {
                    float along=Vector2.Dot(v,direction);
                    if(along<-(s.point-s.from).magnitude || along>3.5f || (v-direction*along).sqrMagnitude>.18f)continue;
                }
                else if(v.sqrMagnitude>radius*radius)continue;
                CrewDamage(s,f,pierce?.81f:.48f);
                if(Anchored(f))continue;
                if(s.site==BaseSite.Crops){f.BriarAge=0;f.BriarTime=f.IceTime=Mathf.Max(f.IceTime,1.35f);}
                if(s.site==BaseSite.Training)f.Position=SolidContact(f,f.Position+Vector2.up*.61f);
            }
        }

        void TickCrew(float dt)
        {
            StepWatch(dt);
            if(deployedResidents==0)return;
            for(int i=crewShots.Count-1;i>=0;i--)
            {
                var s=crewShots[i];
                float age=guardClock-s.start;
                if(age<0)continue;
                if(!s.hit && s.power>0)
                {
                    if(!Attackable(s.target))
                    {
                        s.target=CrewTarget(s.site,s.skill);
                        if(s.target==null){crewShots.RemoveAt(i);continue;}
                    }
                    s.point=EnemyAimPoint(s.target);
                }
                if(!s.hit && age>=s.duration)
                {
                    s.hit=true;
                    LandCrewShot(ref s);
                }
                if(age>s.duration+.44f)crewShots.RemoveAt(i);
                else crewShots[i]=s;
            }
            RemoveDefeatedEnemies();
            foreach(var site in JoinOrder)
            {
                if(!Deployed(site))continue;
                ref var a=ref crewStates[(int)site];
                bool skill=guardClock>=a.special;
                if(guardClock<a.ready && (!skill || guardClock-guards[(int)site].action<1.1f)) continue;
                var target=CrewTarget(site,skill);
                if(target!=null)StartCrewAction(site,target,skill);
            }
        }
    }
}
