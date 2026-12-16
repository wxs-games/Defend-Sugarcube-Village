#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        bool roomProbe;
        Vector2 probePoint;
        System.Action probeClick;
        int craftCaptureFrame=-1;

        public IEnumerator CapturePorterWait()
        {
            if(!manualOutpostPreview || filmingGarden || !wasOnBaseMap || state!=RunState.Ready) yield break;
            const string path="Library/PorterDrawer/";
            Directory.CreateDirectory(path);
            File.WriteAllText(path+"checks.txt","Manual preview copy\n");
            var saved=progress;
            var dock=(dockActive,dockSource,freightPreviewSeconds,Time.captureFramerate,Application.runInBackground);
            var original=(porterSignedAt,signedDeliveryTime,pickupStarted,payoutAt);
            var frame=new Texture2D(920,400,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            filmingGarden=true;
            try
            {
                Application.runInBackground=true;
                Time.captureFramerate=30;
                int n=0;
                foreach(int tier in new[]{2,1,3})
                {
                    progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                    GetBaseSite(BaseSite.Storage).level=tier;
                    var site=tier==1 ? BaseSite.Training : BaseSite.Salvage;
                    var lot=GetBaseSite(site);
                    lot.shipment=lot.stock=3;
                    lot.dockStartedMs=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    dockActive=true;
                    dockSource=site;
                    lot.stockAt=BaseNow;
                    lot.batchesLeft=0;
                    for(int i=0;i<210;i++)
                    {
                        freightPreviewSeconds=4.1f+i/30f;
                        bool sign=site==BaseSite.Salvage && i>=105;
                        if(i==103 && ClaimSiteStock(site,BaseNow)!=0) throw new System.Exception("Early claim");
                        if(sign && i==105)
                        {
                            if(ClaimSiteStock(site,BaseNow)!=3 || ClaimSiteStock(site,BaseNow)!=0)
                                throw new System.Exception("Signature mismatch");
                        }
                        yield return end;
                        var route=site==BaseSite.Training?trainingRoute:millRoute;
                        if(!bramDrawer || (i==89 && !bramOpening) || route?.exitCrops==null || dockActive==sign || lot.shipment!=(sign?0:3) ||
                            progress.salvage!=saved.salvage+(sign?3:0) || progress.training!=saved.training ||
                            Screen.width!=1080 || Screen.height!=2340)
                            throw new System.Exception("Porter standby failed "+site);
                        int top=Mathf.RoundToInt(GardenRect(0,840,1,1).y*2)-200;
                        frame.ReadPixels(new Rect(50,Screen.height-top-400,920,400),0,0,false);
                        File.WriteAllBytes(path+(n++).ToString("D3")+".jpg",frame.EncodeToJPG(98));
                    }
                    File.AppendAllText(path+"checks.txt",tier+" "+site+" early claim blocked, balance checked, signed="+(!dockActive)+"\n");
                }
            }
            finally
            {
                Destroy(frame);
                progress=saved;
                (porterSignedAt,signedDeliveryTime,pickupStarted,payoutAt)=original;
                (dockActive,dockSource,freightPreviewSeconds,Time.captureFramerate,Application.runInBackground)=dock;
                filmingGarden=false;
            }
            File.AppendAllText(path+"checks.txt","Done\n");
        }

        public IEnumerator CapturePatrolSound()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            var previousGreeting=greeting;
            const string path="Library/ScoutSound/";
            Directory.CreateDirectory(path);
            const string log=path+"check.txt";
            var end=new WaitForEndOfFrame();
            var saved=progress;
            var oldSite=selectedBaseSite;
            int oldTab=supplyTab,rate=Time.captureFramerate;
            bool dock=dockActive, recording=false, background=Application.runInBackground;
            var oldSource=dockSource;
            var oldPickup=pickupStarted;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            filmingGarden=true;
            try
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                Application.runInBackground=true;
                Time.captureFramerate=30;
                yield return end;
                if(!gardenerRoomClip) gardenerRoomClip=Resources.Load<AudioClip>("MiniGarden/GardenerRoom");
                AudioReady(gardenerRoomClip);
                var mode=AudioSettings.speakerMode;
                int channels=mode==AudioSpeakerMode.Mono ? 1 : mode==AudioSpeakerMode.Stereo ? 2 : 0;
                File.WriteAllText(log,$"Game view {Screen.width}x{Screen.height} {AudioSettings.outputSampleRate} Hz {mode}\n");
                if(!LoadScoutLayout()) throw new System.Exception("Scout atlas missing or downscaled");
                foreach(var page in scoutPages)
                    File.AppendAllText(log,$"{page.name}: {page.width}x{page.height} {page.format}\n");
                File.AppendAllText(log,$"{scoutQuiet.name}: {scoutQuiet.width}x{scoutQuiet.height} {scoutQuiet.format}\n");
                if(Occupied(BaseSite.Crops)>0 && (!gardenerReply || replyCrops==null))
                    throw new System.Exception("Missing gardener reply");
                StopScoutSteps();
                // The sound comparison needs one greeting followed by one quiet visit.
                greeting=default;
                greeting.Observe(128,true,GardenClock-60,new System.Random(1));
                recording=channels>0 && AudioRenderer.Start();
                File.AppendAllText(log,$"Audio capture {recording}\n");
                using(var stream=File.Create(path+"mix.f32"))
                using(var timing=new StreamWriter(path+"timing.csv"))
                {
                    timing.WriteLine("index,patrol,steps,room,samples,pose");
                    for(int i=0;i<2*PatrolFrames+150;i++)
                    {
                        if(i==2*PatrolFrames)
                        {
                            StopScoutSteps();
                            EnterGardenSite(BaseSite.Crops);
                        }
                        yield return end;
                        if(i==146 || i==PatrolFrames+146)
                            File.AppendAllText(log,$"Frame {i}, garden={Occupied(BaseSite.Crops)}, quiet={quietVisit}\n");
                        int n=recording ? AudioRenderer.GetSampleCountForCaptureFrame() : 0;
                        if(n>0)
                        {
                            using(var pcm=new Unity.Collections.NativeArray<float>(n*channels,Unity.Collections.Allocator.Temp))
                            {
                                if(!AudioRenderer.Render(pcm)) throw new System.Exception("Mixer capture failed");
                                var bytes=new byte[pcm.Length*sizeof(float)];
                                System.Buffer.BlockCopy(pcm.ToArray(),0,bytes,0,bytes.Length);
                                stream.Write(bytes,0,bytes.Length);
                            }
                        }
                        timing.WriteLine(System.FormattableString.Invariant($"{i},{patrolTime:F5},{scoutSteps.isPlaying},{(craftLoop ? craftLoop.time : -1):F5},{n},{(craftRoomActive ? GardenClock-craftRoomStart : -1):F5}"));
                        frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                        File.WriteAllBytes(path+i.ToString("D3")+".jpg",frame.EncodeToJPG(98));
                    }
                }
                File.AppendAllText(log,"Complete\n");
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                Application.runInBackground=background;
                StopCraftLoop();
                StopScoutSteps();
                greeting=previousGreeting;
                progress=saved;
                basePage=BasePage.None;
                selectedBaseSite=oldSite;
                supplyTab=oldTab;
                dockActive=dock;
                dockSource=oldSource;
                pickupStarted=oldPickup;
                Time.captureFramerate=rate;
                Destroy(frame);
                filmingGarden=false;
            }
        }

        public IEnumerator CaptureGardenCrafts(bool warehouse=false) =>
            warehouse ? CaptureDelivery() : CaptureCraftRooms();

        static void CaptureRoomFrame(Texture2D frame,Stream mix,string path,int index,int quality=100)
        {
            int samples=AudioRenderer.GetSampleCountForCaptureFrame();
            if(samples>0)
            using(var pcm=new Unity.Collections.NativeArray<float>(samples*2,Unity.Collections.Allocator.Temp))
            {
                if(!AudioRenderer.Render(pcm)) throw new System.Exception("Craft mixer capture failed");
                var bytes=new byte[pcm.Length*sizeof(float)];
                System.Buffer.BlockCopy(pcm.ToArray(),0,bytes,0,bytes.Length);
                mix.Write(bytes,0,bytes.Length);
            }
            frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
            File.WriteAllBytes(path+index.ToString("D3")+".jpg",frame.EncodeToJPG(quality));
        }

        IEnumerator CaptureDelivery()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            const string path="Library/BramDelivery/", log=path+"checks.txt";
            const int fps=30, segment=390;
            Directory.CreateDirectory(path);
            File.WriteAllText(log,"Isolated delivery check\n");
            var end=new WaitForEndOfFrame();
            var saved=progress;
            var dock=(dockActive,dockSource,pickupStarted,freightPreviewSeconds);
            var foley=(soundingDispatch,previousFreightTick,lastFreightPaint);
            var receipt=(receiptSource,receiptCount,receiptBefore,receiptAfter,receiptStarted);
            var payout=(payoutSite,payoutCount,payoutOrigin,payoutAt);
            var screen=(basePage,selectedBaseSite,returningToTaskGuide,guidedOperation,wasOnBaseMap);
            var service=(serviceGuest,serviceVisitStarted,serviceVisitTime);
            var supply=(supplyTab,exchangeSelection,receiptUntil,nextPresence);
            var scout=(patrolTime,greeting,patrolActive);
            var oldBackground=Application.runInBackground;
            var oldRate=Time.captureFramerate;
            var oldProbe=(roomProbe,probePoint,probeClick);
            var oldCraft=(craftIsSmith,craftRoomStart,craftRoomPaint);
            AudioClip oldClip=craftLoop ? craftLoop.clip : null;
            Texture2D frame=null;
            bool recording=false;
            void Require(bool ok,string why)
            {
                if(ok) return;
                File.AppendAllText(log,"FAILED "+why+"\n");
                throw new System.InvalidOperationException(why);
            }
            void ResetOrders()
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                foreach(var site in new[]{BaseSite.Salvage,BaseSite.Training})
                {
                    var lot=GetBaseSite(site);
                    lot.stock=lot.shipment=lot.batchesLeft=0;
                    lot.stockAt=BaseNow;
                    lot.dockStartedMs=0;
                }
                dockActive=false;
                pickupStarted=payoutAt=-100;
                receiptCount=0;
                freightPreviewSeconds=0;
            }
            int Produce(BaseSite site,int batches)
            {
                // Only advance this copy's production start. Use the normal queue,
                // batch sizes and capacity calculation to determine actual stock.
                long now=BaseNow;
                SetProductionRun(site,batches,now);
                var lot=GetBaseSite(site);
                lot.stockAt=now-(long)batches*SiteBatchSeconds(site);
                UpdateSiteStock(site,now);
                Require(lot.stock>0 && lot.batchesLeft==-1,"Production did not complete: "+site);
                return lot.stock;
            }
            void Probe(BaseSite site)
            {
                probeClick=null;
                probePoint=new Vector2(399,site==BaseSite.Salvage ? 522 : 614);
                roomProbe=true;
            }
            int Balance(BaseSite site) => site==BaseSite.Salvage ? progress.salvage : progress.training;
            filmingGarden=true;
            try
            {
                ResetOrders();
                Application.runInBackground=true;
                Time.captureFramerate=fps;
                returningToTaskGuide=false;
                GetBaseSite(BaseSite.Storage).level=0;
                int before=progress.salvage, batch=Produce(BaseSite.Salvage,1);
                yield return end;
                Require(Screen.width==1080 && Screen.height==2340,"Set Game view to 1080x2340");
                Require(!dockActive && ClaimSiteStock(BaseSite.Salvage,BaseNow)==batch &&
                    ClaimSiteStock(BaseSite.Salvage,BaseNow)==0 && progress.salvage==before+batch,
                    "Without a depot, allow exactly one direct claim");
                File.AppendAllText(log,"No warehouse: direct collection once OK\n");

                // A newly completed production batch must survive a stale callback,
                // even when it has the same resource type as the signed consignment.
                ResetOrders();
                batch=Produce(BaseSite.Salvage,1);
                yield return end;
                Require(dockActive && dockSource==BaseSite.Salvage,"Map did not start the test batch");
                int combined=Produce(BaseSite.Salvage,1);
                EnterGardenSite(BaseSite.Storage);
                Probe(BaseSite.Salvage);
                yield return end;
                Require(probeClick==null && DockSecondsLeft()>0 && !WarehouseReceiptVisible,
                    "In-transit warehouse button was active");
                freightPreviewSeconds=TruckClearAt;
                yield return end;
                roomProbe=false;
                Require(probeClick!=null && combined>batch,"Missing partial shipment test action");
                var stale=probeClick;
                stale();
                var signature=receiptStarted;
                stale();
                Require(receiptCount==batch && receiptStarted==signature && progress.salvage==before+batch &&
                    SiteStock(BaseSite.Salvage,BaseNow)==combined-batch,"Stale action consumed later production");
                LeaveBasePage();
                yield return end;
                Require(wasOnBaseMap && !WarehouseReceiptVisible,"Could not exit during signature");
                EnterGardenSite(BaseSite.Storage);
                yield return end;
                stale();
                Require(!WarehouseReceiptVisible && WarehouseLedgerFrame==0 && progress.salvage==before+batch,
                    "Reopening the depot repeated the receipt");
                File.AppendAllText(log,"Partial shipment, early button, stale callback, exit and reentry OK\n");
                probeClick=null;
                LeaveBasePage();
                ResetOrders();
                before=progress.training;
                batch=Produce(BaseSite.Training,1);
                yield return end;
                Require(dockActive && dockSource==BaseSite.Training,"Missing training ground dispatch");
                freightPreviewSeconds=TruckClearAt;
                ReceiveParcel(BaseSite.Training,Vector2.zero);
                ReceiveParcel(BaseSite.Training,Vector2.zero);
                Require(!dockActive && payoutSite==BaseSite.Training && payoutCount==batch &&
                    progress.training==before+batch && SiteStock(BaseSite.Training,BaseNow)==0,
                    "Map collection failed or duplicated the batch");
                File.AppendAllText(log,"Map collection and matching payout once OK\n");
                ResetOrders();
                foreach(var site in new[]{BaseSite.Salvage,BaseSite.Crops})
                {
                    EnterGardenSite(site);
                    for(int i=0;i<30;i++)
                    {
                        yield return end;
                        if(craftRoomActive && craftLoop && craftLoop.isPlaying && craftIsSmith==(site==BaseSite.Salvage)) break;
                    }
                    var clip=site==BaseSite.Salvage ? smithRoomClip : gardenerRoomClip;
                    Require(clip && craftRoomActive && craftLoop && craftLoop.isPlaying && craftLoop.clip==clip,
                        "Missing room sound "+site);
                    File.AppendAllText(log,clip.name+" playing OK\n");
                    LeaveBasePage();
                }
                for(int i=0;i<5;i++) yield return end;
                Require(wasOnBaseMap && !dockActive && !craftRoomActive,"Idle village after sound checks");
                Require(AudioSettings.speakerMode==AudioSpeakerMode.Stereo,"Stereo Game view required");
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                StopScoutSteps();
                if(uiAudio) uiAudio.Stop();
                recording=AudioRenderer.Start();
                Require(recording,"Unity stereo capture unavailable");
                File.AppendAllText(log,$"Capture {frame.width} {frame.height} {fps} {segment*2} {AudioSettings.outputSampleRate}\n");
                using(var mix=File.Create(path+"mix.f32"))
                foreach(var site in new[]{BaseSite.Salvage,BaseSite.Training})
                {
                    bool sugar=site==BaseSite.Salvage;
                    int start=sugar?0:segment, enter=sugar?252:156, sign=sugar?285:264, leave=sugar?360:345;
                    File.AppendAllText(log,$"Cut {start} {start+enter} {start+sign} {start+leave}\n");
                    int previous=Balance(site), amount=Produce(site,3);
                    freightPreviewSeconds=0;
                    StartDockBatch(BaseNow,System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    Require(dockActive && dockSource==site && GetBaseSite(site).shipment==amount,"Missing freight "+site);
                    for(int i=0;i<segment;i++)
                    {
                        freightPreviewSeconds=(float)i/fps;
                        if(i==30)
                        {
                            ReceiveParcel(site,Vector2.zero);
                            Require(ClaimSiteStock(site,BaseNow)==0 && Balance(site)==previous &&
                                SiteStock(site,BaseNow)==amount && dockActive,"Early claim "+site);
                        }
                        if(i==enter) EnterGardenSite(BaseSite.Storage);
                        if(i==sign-7) Probe(site);
                        if(i==sign)
                        {
                            roomProbe=false;
                            Require(probeClick!=null && DockSecondsLeft()==0,"Missing delivered button "+site);
                            // The editor probe captures RoomButton's actual callback on repaint.
                            probeClick();
                            signature=receiptStarted;
                            probeClick();
                            probeClick=null;
                            Require(!dockActive && WarehouseReceiptVisible && receiptStarted==signature &&
                                receiptSource==site && receiptBefore==previous && receiptAfter==Balance(site) &&
                                receiptCount==amount && Balance(site)-previous==amount && SiteStock(site,BaseNow)==0,
                                "Receipt mismatch "+site);
                            File.AppendAllText(log,$"{site} frame {start+i}: stock {amount}->0, balance {previous}->{Balance(site)}, double press OK\n");
                        }
                        if(i==leave) LeaveBasePage();
                        yield return end;
                        if(i==60)
                        {
                            Require((sugar ? millRoute : trainingRoute)?.track!=null && wasOnBaseMap,"Missing freight atlas "+site);
                            Require(AudioReady(bramLift) && AudioReady(bramStep) && AudioReady(bramSet) &&
                                soundingDispatch==GetBaseSite(site).dockStartedMs,"Missing freight audio "+site);
                            File.AppendAllText(log,$"{site} route and three contact clips loaded OK\n");
                        }
                        if(i>=enter && i<leave)
                        {
                            Require(IsGardenRoom && ledgerCrops!=null && !craftRoomActive &&
                                (!craftLoop || !craftLoop.isPlaying),"Warehouse art or loop audio "+site);
                            if(i<sign) Require(WarehouseClerkPresent == (freightPreviewSeconds >= TruckClearAt),
                                "Clerk entered before the delivery or missed the delivery");
                            if(i<sign) Require(!WarehouseReceiptVisible && WarehouseLedgerFrame==0,"Premature signing");
                            if(i==sign+15) Require(WarehouseLedgerFrame>=12 && WarehouseLedgerFrame<=18,"Signature did not advance");
                            if(i>=sign+33) Require(WarehouseLedgerFrame==29 && receiptStarted==signature,"Signature restarted");
                        }
                        if(i>=leave) Require(wasOnBaseMap && !dockActive && !WarehouseReceiptVisible &&
                            Balance(site)==previous+amount,"Post-delivery state changed "+site);
                        CaptureRoomFrame(frame,mix,path,start+i,98);
                    }
                }
            }
            finally
            {
                if(recording) AudioRenderer.Stop();
                StopCraftLoop();
                if(craftLoop) craftLoop.clip=oldClip;
                (craftIsSmith,craftRoomStart,craftRoomPaint)=oldCraft;
                StopScoutSteps();
                Application.runInBackground=oldBackground;
                Time.captureFramerate=oldRate;
                progress=saved;
                (dockActive,dockSource,pickupStarted,freightPreviewSeconds)=dock;
                (soundingDispatch,previousFreightTick,lastFreightPaint)=foley;
                (receiptSource,receiptCount,receiptBefore,receiptAfter,receiptStarted)=receipt;
                (payoutSite,payoutCount,payoutOrigin,payoutAt)=payout;
                (basePage,selectedBaseSite,returningToTaskGuide,guidedOperation,wasOnBaseMap)=screen;
                (serviceGuest,serviceVisitStarted,serviceVisitTime)=service;
                (supplyTab,exchangeSelection,receiptUntil,nextPresence)=supply;
                (roomProbe,probePoint,probeClick)=oldProbe;
                (patrolTime,greeting,patrolActive)=scout;
                patrolStart=GardenClock-patrolTime;
                scoutPaint=Time.frameCount;
                if(frame) Destroy(frame);
                filmingGarden=false;
            }
            File.AppendAllText(log,"Done\n");
        }

        IEnumerator CaptureCraftRooms()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            const string path="Library/GardenCrafts/";
            Directory.CreateDirectory(path);
            string log=path+"checks.txt";
            File.WriteAllText(log,$"Manual village {Screen.width}x{Screen.height}\n");
            var end=new WaitForEndOfFrame();
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var saved=progress;
            var oldSite=selectedBaseSite;
            int oldTab=supplyTab,rate=Time.captureFramerate;
            bool dock=dockActive;
            var oldSource=dockSource;
            var oldPickup=pickupStarted;
            filmingGarden=true;
            try
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                Time.captureFramerate=30;
                int channels=AudioSettings.speakerMode==AudioSpeakerMode.Stereo?2:1;
                if(channels!=2 || !AudioRenderer.Start()) throw new System.Exception("Stereo capture unavailable");
                try
                {
                File.AppendAllText(log,$"Stereo {AudioSettings.outputSampleRate} Hz\n");
                using(var mix=File.Create(path+"mix.f32"))
                for(int i=0;i<450;i++)
                {
                    if(i==90 || i==270)
                    {
                        EnterGardenSite(i==90 ? BaseSite.Salvage : BaseSite.Crops);
                        craftCaptureFrame=0;
                    }
                    if(i==225 || i==435)
                    {
                        LeaveBasePage();
                        craftCaptureFrame=-1;
                    }
                    yield return end;
                    if(i==2 || i==92 || i==272 || i==440)
                    {
                        File.AppendAllText(log,$"{i} {basePage}, map={wasOnBaseMap}, sound={craftLoop && craftLoop.isPlaying}, smith={craftIsSmith}\n");
                        if(i==2)
                            foreach(var pages in new[]{smithPages,gardenerPages})
                                foreach(var page in pages)
                                {
                                    if(!page || smithCrops==null || gardenerCrops==null || replyCrops==null) throw new System.Exception("Missing or downscaled craft sheet");
                                    File.AppendAllText(log,$"{page.name} {page.width}x{page.height}, format={page.format}\n");
                                }
                        if(craftCaptureFrame>=0 && (!craftRoomActive || !IsGardenRoom || craftIsSmith!=(i==92)))
                            throw new System.Exception("Missing craft clip or room at "+i);
                    }
                    CaptureRoomFrame(frame,mix,path,i);
                    if(craftCaptureFrame>=0) craftCaptureFrame++;
                }
                }
                finally { AudioRenderer.Stop(); }
                File.AppendAllText(log,"Done\n");
            }
            finally
            {
                StopCraftLoop();
                craftCaptureFrame=-1;
                progress=saved;
                basePage=BasePage.None;
                selectedBaseSite=oldSite;
                supplyTab=oldTab;
                dockActive=dock;
                dockSource=oldSource;
                pickupStarted=oldPickup;
                Time.captureFramerate=rate;
                Destroy(frame);
                filmingGarden=false;
            }
        }

        public IEnumerator CaptureGardenRooms()
        {
            if(!manualOutpostPreview || filmingGarden || !wasOnBaseMap || state!=RunState.Ready) yield break;
            const string output="Library/GardenRooms/";
            const string log=output+"checks.txt";
            Directory.CreateDirectory(output);
            File.WriteAllText(log,"Room preview started\n");
            var end=new WaitForEndOfFrame();
            yield return end;
            if(Screen.width!=1080 || Screen.height!=2340) { File.AppendAllText(log,"Expected 1080 x 2340"); yield break; }
            filmingGarden=true;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var saved=progress;
            var rate=Time.captureFramerate;
            bool dock=dockActive;
            var source=dockSource;
            var pickup=pickupStarted;
            var previousSite=selectedBaseSite;
            var tabs=supplyTab;
            var oldGuide=guidePage;
            var oldBoost=nextJobBoostAt;
            var order=new[]{BaseSite.Command,BaseSite.Storage,BaseSite.Salvage,BaseSite.Training,BaseSite.Lookout,BaseSite.Crops,BaseSite.Post};
            var touch=new[]{Vector2.zero,new Vector2(399,522),new Vector2(264,842),new Vector2(111,842),
                new Vector2(402,876),new Vector2(258,397),new Vector2(413,649)};
            try
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                Time.captureFramerate=24;
                for(int i=0;i<order.Length*108+18;i++)
                {
                    int j=i/108,k=i%108;
                    if(j<order.Length)
                    {
                        var site=order[j];
                        if(k==16)
                        {
                            EnterGardenSite(site);
                            if(!IsGardenRoom) throw new System.Exception("No room "+site);
                            File.AppendAllText(log,site+" "+basePage+"\n");
                        }
                        if(k==51 && j>0)
                        {
                            probeClick=null;
                            roomProbe=true;
                            probePoint=touch[j];
                        }
                        if(k==59 && j>0)
                        {
                            roomProbe=false;
                            if(probeClick==null) throw new System.Exception("Missing action "+site);
                            probeClick.Invoke();
                            probeClick=null;
                        }
                        if(k==94 && j>0)
                        {
                            bool ok=site switch {
                                BaseSite.Storage=>progress.salvage==saved.salvage+9 && SiteStock(BaseSite.Salvage,BaseNow)==0,
                                BaseSite.Salvage=>GetBaseSite(site).batchesLeft==3,
                                BaseSite.Training=>GetBaseSite(site).batchesLeft==1,
                                BaseSite.Lookout=>guidePage==0,
                                BaseSite.Crops=>supplyTab==1,
                                BaseSite.Post=>progress.baseOperations.jobs[0].readyAt>0,
                                _=>false
                            };
                            File.AppendAllText(log,site+" action "+ok+"\n");
                        }
                        if(k==107) LeaveBasePage();
                    }
                    yield return end;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(output+i.ToString("D3")+".jpg",frame.EncodeToJPG(92));
                }
                File.AppendAllText(log,"Done\n");
            }
            finally
            {
                roomProbe=false;
                probeClick=null;
                progress=saved;
                basePage=BasePage.None;
                dockSource=source;
                dockActive=dock;
                pickupStarted=pickup;
                selectedBaseSite=previousSite;
                nextJobBoostAt=oldBoost;
                supplyTab=tabs;
                guidePage=oldGuide;
                Time.captureFramerate=rate;
                Destroy(frame);
                filmingGarden=false;
            }
        }
    }
}
#endif
