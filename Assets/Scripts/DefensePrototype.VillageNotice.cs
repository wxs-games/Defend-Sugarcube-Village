using UnityEngine;
using System;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        [Serializable] sealed class VillageNotice
        {
            public int kind, hits, rules;
            public long next, deadline, started;
            public long[] jobs=new long[3];
            public bool Prepared(int i,long now) => jobs[i]>0 && jobs[i]<=Math.Min(now,deadline);
            public int Count(long now) => (Prepared(0,now)?1:0)+(Prepared(1,now)?1:0)+(Prepared(2,now)?1:0);
            public int Score(long now)
            {
                int n=Prepared(1,now)?2:0;
                if(rules==1 && kind==2) n+=Load;
                else for(int i=0;i<10;i++) n+=((hits>>i)&1)*(rules==1 && kind==1?2:1);
                return Math.Min(10,n);
            }
            public int Load
            {
                get
                {
                    int sum=0;
                    for(int i=0;i<Weights.Length;i++)if((hits&(1<<i))!=0)sum+=Weights[i];
                    return sum;
                }
            }
            public float Duration => rules==0?9+Window:kind==0?10.5f+Window:Prepared(0,deadline)?15:13;
            public float Window => Prepared(0,deadline)?3.1f:2.1f;
            public float Elapsed(long now) => (now-started)*.001f;
            public bool Finished(long now) => started>0 && (Elapsed(now)>=Duration || (rules==1 && ((kind==1 && hits==31) || (kind==0 && hits==1023 && Elapsed(now)>11.6f))));
            public int Sugar(long now) => 3+Count(now)+Score(now)+(Prepared(2,now)?3:0);
        }
        static readonly string[] NoticeTitles={"蚁群来袭","暴雨将至","草莓蛋糕"};
        static readonly string[] NoticeStory={"蚂蚁闻到了糖香，快守住村口！","大雨要来了，别让方糖受潮！","桌边落下了蛋糕，快去捡碎块！"};
        static readonly string[] NoticeVerb={"迎战","修补","搬运"};
        static readonly string[] NoticeHint={"点选左中右三路，指挥米洛投掷橡果","把下方的补片拖到漏水的屋瓦上","选蛋糕凑满 10 格，再点一次可撤回"};
        static readonly string[] NoticeResult={"守住村口","雨过天晴","满载而归"};
        static readonly string[] NoticeJobs={"熬制松脂","布置路障","转移方糖","缝制雨布","架好水桶","垫高糖箱","铺开餐巾","招呼帮手","加固背篓"};
        static readonly string[] NoticeEffects={"延缓行军","防守加 2 分","多保住 3 方糖","争取 2 秒修补时间","接雨加 2 分","多保住 3 方糖","多出 2 秒装箱时间","帮手加 2 分","多带回 3 方糖"};
        static readonly BaseSite[] NoticeSites={BaseSite.Salvage,BaseSite.Command,BaseSite.Storage,BaseSite.Salvage,BaseSite.Command,BaseSite.Storage,BaseSite.Command,BaseSite.Post,BaseSite.Salvage};
        VillageNotice Notice => progress.baseOperations.notice;
        bool NoticeLive => progress?.baseOperations?.notice?.deadline>0;
        int noticeFocus=-1;
        Texture2D noticeAnt,noticeItems;
        long NoticeNow {
            get {
#if UNITY_EDITOR
                if(noticeTestTime>0) return noticeTestTime;
#endif
                return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }
        void TickNotice()
        {
#if UNITY_EDITOR
            if(filmingGarden && noticeTestTime==0)return;
#endif
            if(state!=RunState.Ready || !wasOnBaseMap || basePage!=BasePage.None || choosingStage || showLoadout ||
               progress?.baseOperations==null || progress.clearedStages<1 || Occupied(BaseSite.Salvage)==0 || NoticeLive) return;
            var n=progress.baseOperations.notice??=new VillageNotice();
            if(n.next==0){n.next=NoticeNow+45000; SaveProgress();return;}
            if(NoticeNow<n.next) return;
            n.deadline=NoticeNow+(n.kind==1?180000:300000);
            SaveProgress();
            PlayUiSound(n.kind==2?UiSound.UpgradeOffer:UiSound.IncomingWarning);
        }
        static string NoticeClock(long ms)
        {
            long s=Math.Max(0,(ms+999)/1000);
            return $"{s/60:00}:{s%60:00}";
        }
        void VisitNotice(int slot=-1)
        {
            if(!NoticeLive || state!=RunState.Ready) return;
            returningToTaskGuide=false;
            noticeFocus=slot;
            basePage=BasePage.Notice;
        }
        bool InNotice(VillageNotice n) => state==RunState.Ready && basePage==BasePage.Notice && NoticeLive && n==Notice;
        void AssignNotice(VillageNotice n,int i)
        {
            long now=NoticeNow;
            if(!InNotice(n)||n.started!=0||noticeFocus!=i||n.jobs[i]!=0||now>=n.deadline)return;
            n.jobs[i]=now+(12+6*i)*1000;
            // A late assignment can't be completed after the event arrives.
            if(n.jobs[i]>n.deadline){n.jobs[i]=0;return;}
            noticeFocus=-1;
            SaveProgress();
        }
        void StartNotice(VillageNotice n)
        {
            long now=NoticeNow;
            if(!InNotice(n)||n.started!=0||(now<n.deadline && n.Count(now)<3))return;
            n.deadline=Math.Min(now,n.deadline);
            n.started=now;
            n.rules=1;
            draggingPatch=false;
            shotAt=-100;
            hitAnt=-1;
            overweightUntil=0;
            noticeHitTime=-100;
            noticeFocus=-1;
            SaveProgress();
        }
        void CollectNotice(VillageNotice n)
        {
            long now=NoticeNow;
            if(!InNotice(n)||!n.Finished(now)) return;
            int sugar=n.Sugar(now), leaves=n.Score(now)/4;
            progress.baseOperations.notice=new VillageNotice{kind=(n.kind+1)%3,next=now+900000};
            LeaveBasePage();
            CreditBaseReward(sugar,leaves);
        }

        void NoticeIcon(Rect r,int kind,float phase)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(kind==0)
            {
                if(!noticeAnt)noticeAnt=Resources.Load<Texture2D>("MiniGarden/StrideAnt");
                int f=Mathf.FloorToInt(Mathf.Repeat(phase,1)*32);
                GUI.DrawTextureWithTexCoords(r,noticeAnt,new Rect(f%8/8f,.75f-f/8*.25f,.125f,.25f));
            }
            else
            {
                if(!noticeItems)noticeItems=Resources.Load<Texture2D>("MiniGarden/VillageWeather");
                GUI.DrawTextureWithTexCoords(r,noticeItems,new Rect((kind-1)*.5f,0,.5f,1));
            }
        }
        Vector2 noticeBurst;
        double noticeHitTime=-100;
        void NoticeAtmosphere(float top,float height)
        {
            if(Event.current.type!=EventType.Repaint || !NoticeLive || Notice.kind!=1 || Notice.Finished(NoticeNow))return;
            float time=(float)GardenClock;
            int streaks=Notice.deadline<=NoticeNow?65:21;
            for(int i=0;i<streaks;i++)
            {
                float t=Mathf.Repeat(time*(.75f+i%6*.12f)+i*.618f,1);
                float x=Mathf.Repeat(71*i-58*t,540);
                GardenBox(new Rect(x,top+t*(height-18),2,9+i%9),new Color(.72f,.91f,1,.54f),1);
            }
        }
        void NoticeBanner(float top)
        {
            if(!NoticeLive)return;
            var n=Notice;
            long now=NoticeNow;
            string status=n.Finished(now)?"领取":n.started>0?"继续":now>=n.deadline?NoticeVerb[n.kind]:NoticeClock(n.deadline-now);
            var r=new Rect(16,top+64,228,52);
            if(liveCard.Overlaps(r))r.x=296;
            GardenFrame(r,18);
            GardenBox(new Rect(r.x+6,r.y+5,42,42),Honey,19);
            NoticeIcon(new Rect(r.x+5,r.y+4,44,44),n.kind,(float)GardenClock);
            GUI.Label(new Rect(r.x+47,r.y,99,52),NoticeTitles[n.kind],homeWeaponStatusStyle);
            GardenBox(new Rect(r.x+146,r.y+9,74,34),new Color32(164,69,32,255),12);
            GUI.Label(new Rect(r.x+146,r.y,74,52),status,homeWeaponStatusStyle);
            if(GardenTap(r))VisitNotice();
        }
        BaseSite NoticeRoom
        {
            get
            {
                var site=noticeFocus<0?BaseSite.Lookout:NoticeSites[Notice.kind*3+noticeFocus];
                return Occupied(site)>0?site:BaseSite.Command;
            }
        }
        void NoticeRow(float y,string title,string detail,string action,Action click,bool active)
        {
            RoomPanel(new Rect(30,y,480,96));
            RoomLabel(new Rect(49,y+10,269,37),title,labelStyle);
            RoomLabel(new Rect(49,y+48,268,33),detail,captionStyle);
            RoomButton(new Rect(329,y+19,162,58),action,Mint,click,active);
        }
        void DrawNotice(float footer)
        {
            var n=Notice;
            long now=NoticeNow;
            int kind=n.kind, offset=kind*3;
            bool arrived=now>=n.deadline;
            bool done=n.Finished(now);
            int count=n.Count(now);
            string status=done?"结算":n.started>0?NoticeClock(n.started+(long)(n.Duration*1000)-now):arrived?"已到达":NoticeClock(n.deadline-now);
            GardenFrame(new Rect(30,379,480,73),18);
            NoticeIcon(new Rect(42,385,61,61),kind,(float)GardenClock);
            GUI.Label(new Rect(113,380,250,70),done && n.Score(now)>=6?NoticeResult[kind]:NoticeTitles[kind],roomTitle);
            GUI.Label(new Rect(355,382,148,67),status,roomLight);
            if(done)
            {
                RoomPanel(new Rect(30,473,480,282));
                GUI.Label(new Rect(46,496,448,58),$"准备 {count}/3    得分 {n.Score(now)}/10",roomCenter);
                RoomMeter(new Rect(81,571,378,16),n.Score(now)*.1f);
                RoomIcon(new Rect(107,625,54,54),0);
                RoomIcon(new Rect(287,625,54,54),1);
                GUI.Label(new Rect(160,625,85,54),$"+{n.Sugar(now)}",roomDark);
                GUI.Label(new Rect(340,625,85,54),$"+{n.Score(now)/4}",roomDark);
                RoomButton(new Rect(52,780,436,71),"收下报酬",Mint,()=>CollectNotice(n));
                return;
            }
            if(n.started>0)
            {
                if(n.rules==0) {GUI.Label(new Rect(40,505,460,65),"原有进度已保留，稍后结算",roomCenter);return;}
                DrawNoticeRound(n,now,footer);return;
            }
            if(noticeFocus>=0)
            {
                int i=noticeFocus,j=offset+i;
                RoomPanel(new Rect(30,469,480,218));
                GUI.Label(new Rect(44,490,452,53),NoticeJobs[j],roomDark);
                GUI.Label(new Rect(44,550,452,38),NoticeEffects[j],roomCenter);
                GUI.Label(new Rect(44,598,452,42),NoticeRoom==NoticeSites[j]?"交给这里的村民，不消耗库存":"设施未建好，由大厅临时帮忙",roomCenter);
                RoomButton(new Rect(52,716,436,64),arrived?"准备已结束":$"安排工作  ·  {12+i*6} 秒",Mint,
                    ()=>AssignNotice(n,i),n.deadline-now>=(12+i*6)*1000);
                RoomButton(new Rect(52,797,436,61),"返回事件",Amber,()=>VisitNotice());
                return;
            }
            GUI.Label(new Rect(30,455,480,52),arrived?NoticeHint[kind]:NoticeStory[kind],roomCenter);
            for(int i=0;i<3;i++)
            {
                int slot=i,j=offset+i;
                bool ready=n.Prepared(i,now);
                BaseSite site=NoticeSites[j];
                string label=ready?"已备好":arrived?"准备结束":n.jobs[i]>0?NoticeClock(n.jobs[i]-now):
                   n.deadline-now<(12+i*6)*1000?"时间不足":RoomNames[(int)(Occupied(site)>0?site:BaseSite.Command)];
                NoticeRow(510+104*i,NoticeJobs[j],NoticeEffects[j],label,()=>VisitNotice(slot),
                    n.jobs[i]==0 && n.deadline-now>=(12+i*6)*1000);
            }
            RoomButton(new Rect(49,840,442,66),arrived?"开始"+NoticeVerb[kind]:count==3?"提前"+NoticeVerb[kind]:$"准备 {count}/3  ·  到时可直接参加",Mint,
                ()=>StartNotice(n),arrived||count==3);
        }

    }
}
