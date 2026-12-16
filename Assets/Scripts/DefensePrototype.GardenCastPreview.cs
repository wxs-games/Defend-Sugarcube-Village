#if UNITY_EDITOR
using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        bool recordingCast;
        readonly List<string> castContacts=new List<string>();

        void CheckMailSequence()
        {
            var sequence=new MailSequence();
            double start=GardenClock;
            sequence.Add(true);
            sequence.Add(true);
            sequence.Add(false);
            sequence.Add(false);
            for(int i=0;i<=120;i++)
            {
                int expected=i<72 ? 60+i%36 : i<120 ? 96+i%24 : 0;
                if(sequence.Pose(start+i/30.0,i,false)!=expected || sequence.Active!=(i<120))
                    throw new System.InvalidOperationException("Mail sequence frame "+i);
            }
        }

        public IEnumerator CaptureVillageCast()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            CheckMailSequence();
            const string path="Library/VillageCast/", log=path+"checks.txt";
            const int count=675;
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Isolated village cast\n");
            var saved=progress;
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var foley=(soundingDispatch,previousFreightTick,lastFreightPaint);
            var receipt=(receiptSource,receiptCount,receiptBefore,receiptAfter,receiptStarted);
            var payout=(payoutSite,payoutCount,payoutOrigin,payoutAt);
            var screen=(basePage,selectedBaseSite,returningToTaskGuide,guidedOperation,wasOnBaseMap);
            var service=(serviceGuest,serviceVisitStarted,serviceVisitTime);
            var supply=(supplyTab,exchangeSelection,receiptUntil,nextPresence);
            var scout=(patrolTime,greeting,patrolActive);
            var controls=(guidePage,nextJobBoostAt,roomProbe,probePoint,probeClick,mail);
            var settings=(Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            bool recording=false;
            Texture2D frame=null;
            void Check(bool pass,string message)
            {
                if(pass) return;
                File.AppendAllText(log,"FAILED "+message+"\n");
                throw new System.InvalidOperationException(message);
            }
            void Probe(float y)
            {
                probePoint=new Vector2(410,y);
                roomProbe=true;
                probeClick=null;
            }
            void Press()
            {
                roomProbe=false;
                Check(probeClick!=null,"Missing button at "+probePoint);
                PlayUiSound(UiSound.Click);
                probeClick();
            }
            void Still(string name)
            {
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(path+name+".jpg",frame.EncodeToJPG(96));
            }
            filmingGarden=true;
            try
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                Application.runInBackground=true;
                Time.captureFramerate=30;
                returningToTaskGuide=roomProbe=dockActive=false;
                pickupStarted=payoutAt=-100;
                mail=new MailSequence();
                receiptCount=0;
                var data=progress.baseOperations;
                foreach(var lot in data.sites)
                {
                    lot.level=2;
                    lot.upgradeAt=lot.dockStartedMs=0;
                    lot.stock=lot.shipment=lot.batchesLeft=0;
                    lot.stockAt=BaseNow;
                }
                data.crewDay=data.energyDay="";
                data.jobs=new[]{new BaseJobProgress(),new BaseJobProgress()};
                data.claimed=0;
                data.trackedTask=BaseTasks[0].Id;
                data.reached|=data.trackedTask;
                var job=data.jobs[0];
                var gym=GetBaseSite(BaseSite.Training);
                var sites=new[]{BaseSite.Command,BaseSite.Training,BaseSite.Lookout,BaseSite.Post};
                yield return end;
                Check(Screen.width==1080 && Screen.height==2340 && AudioSettings.speakerMode==AudioSpeakerMode.Stereo,
                    "Need 1080x2340 stereo game view");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                for(int tier=0;tier<=3;tier++)
                {
                    foreach(var site in sites) GetBaseSite(site).level=tier;
                    yield return end;
                    foreach(var site in sites) Check(Occupied(site)==tier,"Wrong lot "+site);
                    Still("tier"+tier);
                }
                foreach(var site in sites) GetBaseSite(site).level=site==BaseSite.Command?3:2;
                foreach(var take in new[]{hazel,pip,fern,kit})
                {
                    Check(take.frames!=null,"Atlas "+take.name);
                    File.AppendAllText(log,take.name+" "+take.frames.Length+" poses, "+take.pages[0].format+"\n");
                }
                foreach(var site in sites)
                {
                    EnterGardenSite(site);
                    yield return end;
                    Check(castSite==site && castPaint==Time.frameCount,"Room "+site);
                    LeaveBasePage();
                }
                yield return end;
                Check(AudioReady(mapFold) && AudioReady(scopeCatch) && AudioReady(postmark) &&
                    AudioReady(padJab) && AudioReady(padHook),"Missing Foley");
                Check(LookoutAlert && !MailReady(BaseNow) && !dockActive,"Initial task or mail state");
                File.AppendAllText(log,"Vacant plots and tiers 1-3, all rooms and five clips OK\n");
                castContacts.Clear();
                recordingCast=true;
                StopScoutSteps();
                if(uiAudio) uiAudio.Stop();
                recording=AudioRenderer.Start();
                Check(recording,"AudioRenderer unavailable");
                File.AppendAllText(log,$"Capture {frame.width} {frame.height} 30 {count} {AudioSettings.outputSampleRate}\n");
                int energy=AvailableBaseEnergy(SupplyDay),balance=progress.salvage;
                int contacts=0;
                double stamp=0,letter=0;
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<count;i++)
                {
                    if(i==60) EnterGardenSite(BaseSite.Command);
                    if(i==153) EnterGardenSite(BaseSite.Training);
                    if(i==237)
                    {
                        Check(castContacts.Count==4 && castWorking,"Three contacts and a fold");
                        gym.stock=SiteCapacity(BaseSite.Training);
                    }
                    if(i==282)
                    {
                        Check(!castWorking && castContacts.Count==4,"Training should stop at capacity");
                        File.AppendAllText(log,"3 hits, then full stock with no extra hits OK\n");
                        gym.stock=0;
                        gym.stockAt=BaseNow;
                        EnterGardenSite(BaseSite.Lookout);
                    }
                    if(i==405) EnterGardenSite(BaseSite.Post);
                    if(i==456) Probe(CanSendCrew(SupplyDay)?649:683);
                    if(i==465)
                    {
                        Press();
                        stamp=mail.End;
                        Check(job.readyAt>BaseNow && !job.WithCrew && stamp==GardenClock+1.2,"Normal dispatch");
                    }
                    if(i==471)
                    {
                        probeClick();
                        Check(mail.End==stamp && AvailableBaseEnergy(SupplyDay)==energy-BaseJobs[0].Energy,
                            "Second press changed stamp or energy");
                        ClaimBaseJob(0,BaseNow);
                        Check(mail.End==stamp && progress.salvage==balance,"Early claim");
                        probeClick=null;
                    }
                    if(i==525)
                    {
                        Check(castContacts.FindAll(x=>x=="Postmark").Count==1,"Expected one stamp");
                        job.readyAt=BaseNow;
                        Check(MailReady(BaseNow),"Ordinary job did not notify");
                        LeaveBasePage();
                    }
                    if(i==558) EnterGardenSite(BaseSite.Post);
                    if(i==589) Probe(683);
                    if(i==597)
                    {
                        Press();
                        letter=mail.End;
                        Check(letter==GardenClock+.8 && !MailReady(BaseNow),"Claim response");
                    }
                    if(i==603)
                    {
                        probeClick();
                        probeClick=null;
                        Check(mail.End==letter && progress.salvage==balance+BaseJobs[0].Parts,"Duplicate reward");
                        File.AppendAllText(log,$"Ordinary dispatch, early claim, ready alert, claim {balance}->{progress.salvage}, duplicate presses OK\n");
                    }
                    if(i==633) LeaveBasePage();
                    yield return end;
                    if(i==299) Check(castAlert && castSite==BaseSite.Lookout,"No alert wave");
                    while(contacts<castContacts.Count)
                        File.AppendAllText(log,$"Sound {i} {castContacts[contacts++]}\n");
                    CaptureRoomFrame(frame,mix,path,i,96);
                }
                Check(string.Join(",",castContacts)=="MapFold,PadJab,PadHook,PadHook,ScopeCatch,Postmark,MapFold",
                    "Unexpected Foley: "+string.Join(",",castContacts));
                Check(wasOnBaseMap && !craftRoomActive,"Map restore");
            }
            finally
            {
                recordingCast=false;
                if(recording) AudioRenderer.Stop();
                StopScoutSteps();
                (Application.runInBackground,Time.captureFramerate)=settings;
                progress=saved;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                (soundingDispatch,previousFreightTick,lastFreightPaint)=foley;
                (receiptSource,receiptCount,receiptBefore,receiptAfter,receiptStarted)=receipt;
                (payoutSite,payoutCount,payoutOrigin,payoutAt)=payout;
                (basePage,selectedBaseSite,returningToTaskGuide,guidedOperation,wasOnBaseMap)=screen;
                (serviceGuest,serviceVisitStarted,serviceVisitTime)=service;
                (supplyTab,exchangeSelection,receiptUntil,nextPresence)=supply;
                (guidePage,nextJobBoostAt,roomProbe,probePoint,probeClick,mail)=controls;
                (patrolTime,greeting,patrolActive)=scout;
                patrolStart=GardenClock-patrolTime;
                scoutPaint=Time.frameCount;
                castPaint=lastPracticePaint=-5;
                if(frame) Destroy(frame);
                filmingGarden=false;
            }
            File.AppendAllText(log,"Done\n");
        }
    }
}
#endif
