#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        long noticeTestTime;
        public IEnumerator CaptureNotices()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            const string path="Library/NoticeFilm/";
            Directory.CreateDirectory(path);
            string log=path+"checks.txt";
            File.WriteAllText(log,"Isolated notice preview. Accelerated preparation, real-time rounds.\n");
            var saved=progress;
            var settings=(Time.captureFramerate,Application.runInBackground,serviceGuest,serviceVisitStarted,serviceVisitTime,dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var end=new WaitForEndOfFrame();
            Texture2D frame=null;
            bool audio=false;
            void Require(bool ok,string message)
            {
                if(ok)return;
                File.AppendAllText(log,"FAILED "+message+"\n");
                throw new System.Exception(message);
            }
            filmingGarden=true;
            try
            {
                Time.captureFramerate=30;
                Application.runInBackground=true;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.clearedStages=5;
                GetBaseSite(BaseSite.Salvage).level=2;
                noticeTestTime=BaseNow*1000;
                progress.baseOperations.notice=null;
                TickNotice();
                Require(!NoticeLive && Notice.next>noticeTestTime,"delay");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                audio=AudioRenderer.Start();
                Require(audio && Screen.width==1080 && Screen.height==2340,"audio or portrait");
                using(var mix=File.Create(path+"mix.f32"))
                for(int k=0;k<3;k++)
                {
                    noticeTestTime=Notice.next;
                    TickNotice();
                    var n=Notice;
                    long origin=noticeTestTime;
                    Require(NoticeLive && n.kind==k && n.deadline-origin==(k==1?180000:300000),"rotation");
                    for(int f=0;f<720;f++)
                    {
                        noticeTestTime=origin+f*34;
                        if(f==40)VisitNotice();
                        if(f>=155)noticeTestTime=origin+31000;
                        if(f>=155 && k==1)noticeTestTime=n.deadline+2000;
                        if(f==157)
                        {
                            progress.baseOperations.notice=JsonUtility.FromJson<VillageNotice>(JsonUtility.ToJson(n));
                            n=Notice;
                            Require(n.Count(NoticeNow)==3,"saved workers");
                        }
                        if(f>185)noticeTestTime=n.started+(f-185)*1000/30;
                        roomProbe=false;
                        probeClick=null;
                        void Tap(float x,float y){roomProbe=true;probePoint=new Vector2(x,y);}
                        if(f==62 || f==100 || f==128)Tap(405,f==62?558:f==100?662:766);
                        if(f==85 || f==115 || f==144)Tap(265,750);
                        if(f==185)Tap(270,870);
                        int step=f-185;
                        if(step>0)
                        {
                            if(k==0)
                            {
                                for(int j=0;j<10;j++)if(step==Mathf.RoundToInt((AntStart(j)+1.25f)*30))
                                    NoticeInput(n,new Vector2(Lane(AttackLanes[j]),765),EventType.MouseDown);
                            }
                            if(k==1)
                            {
                                int j=step/80;
                                int r=step%80;
                                if(j<5 && r>=29 && r<=64)
                                {
                                    Vector2 point=Vector2.Lerp(PatchDock,Leaks[j],Mathf.SmoothStep(0,1,(r-29)/35f));
                                    NoticeInput(n,point,r==29?EventType.MouseDown:r==64?EventType.MouseUp:EventType.MouseDrag);
                                }
                            }
                            if(k==2)
                            {
                                if(step==34)NoticeInput(n,Plate(0),EventType.MouseDown);
                                if(step==75)NoticeInput(n,Plate(2),EventType.MouseDown);
                                if(step==76)Require(n.Load==6,"overweight");
                                if(step==133||step==173)NoticeInput(n,Plate(1),EventType.MouseDown);
                                if(step==174)Require(n.Load==6,"undo");
                                if(step==222)NoticeInput(n,Plate(4),EventType.MouseDown);
                            }
                            if(step==455)Require(n.hits==(k==0?1023:k==1?31:17),"round "+k+" mask "+n.hits);
                        }
                        if(f==698)Tap(252,810);
                        yield return end;
                        CaptureRoomFrame(frame,mix,path,k*720+f,93);
                        if(roomProbe)
                        {
                            Require(probeClick!=null,$"tap {k} {f}");
                            int before=progress.salvage;
                            var press=probeClick;
                            press();
                            if(f==698)
                            {
                                press();
                                Require(!NoticeLive && progress.salvage-before==n.Sugar(NoticeNow) && n.Score(NoticeNow)==10,"award");
                                File.AppendAllText(log,$"OK event {k} jobs 3 hits {n.hits} sugar {progress.salvage-before} duplicate blocked\n");
                            }
                            if(f==185)Require(n.started>0,"start");
                        }
                    }
                }
                var offline=new VillageNotice{deadline=NoticeNow-70000,started=NoticeNow-70000};
                Require(offline.Finished(NoticeNow) && offline.Sugar(NoticeNow)==3,"offline");
                File.AppendAllText(log,"Done\n");
            }
            finally
            {
                if(audio)AudioRenderer.Stop();
                if(frame)Destroy(frame);
                progress=saved;
                noticeTestTime=0;
                noticeFocus=-1;
                basePage=BasePage.None;
                (Time.captureFramerate,Application.runInBackground,serviceGuest,serviceVisitStarted,serviceVisitTime,dockActive,dockSource,pickupStarted,freightPreviewSeconds)=settings;
                roomProbe=filmingGarden=false;
                probeClick=null;
            }
        }
    }
}
#endif
