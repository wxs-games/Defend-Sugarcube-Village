#if UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        bool filmingGarden;

        public IEnumerator CaptureGardenGrowth()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            filmingGarden=true;
            const string output="Library/GardenGrowth/";
            Directory.CreateDirectory(output);
            var end=new WaitForEndOfFrame();
            yield return end;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var saved=progress;
            bool savedDock=dockActive;
            var savedSource=dockSource;
            var oldRate=Time.captureFramerate;
            var order=new[]{BaseSite.Command,BaseSite.Lookout,BaseSite.Salvage,BaseSite.Storage,BaseSite.Training,BaseSite.Crops,BaseSite.Post};
            const string report=output+"checks.txt";
            File.WriteAllText(report,"Isolated preview\n");
            try
            {
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                var data=progress.baseOperations;
                data.sites=new BaseSiteProgress[4];
                InitializeBaseSites(data);
                for(int n=4;n<7;n++) if(data.sites[n].level!=1) throw new System.Exception("Migration failed");
                File.AppendAllText(report,"4 -> 7 migration OK\n");
                data.sites=null;
                InitializeBaseSites(data);
                foreach(var lot in data.sites) if(lot.level!=0) throw new System.Exception("Expected empty lot");
                data.claimed=0;
                data.reached=0;
                progress.salvage=256;
                dockActive=false;
                builtAt=-10;
                pickupStarted=-100;
                Time.captureFramerate=24;
                for(int i=0;i<576;i++)
                {
                    int local=i-36;
                    int tier=local/156+1;
                    int index=local%156/17;
                    if(local>=0 && tier<=3 && index<7 && local%156%17==0)
                    {
                        var site=order[index];
                        var lot=GetBaseSite(site);
                        int cost=BuildSiteCost(site,lot.level),before=progress.salvage;
                        basePage=BasePage.Construction;
                        ImproveBaseSite(site,BaseNow);
                        if(tier>1)
                        {
                            if(lot.upgradeAt<=BaseNow) throw new System.Exception("Timer missing");
                            CompleteBaseSiteUpgrade(site,BaseNow,false);
                            if(lot.level!=tier-1) throw new System.Exception("Early upgrade");
                            // Advance the test deadline without changing device time or spending currency.
                            lot.upgradeAt=BaseNow;
                            CompleteBaseSiteUpgrade(site,BaseNow,false);
                        }
                        if(lot.level!=tier || progress.salvage!=before-cost)
                            throw new System.Exception("Upgrade failed "+site);
                        File.AppendAllText(report,site+" "+tier+" OK\n");
                    }
                    yield return end;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(output+i.ToString("D3")+".jpg",frame.EncodeToJPG(93));
                }
                File.AppendAllText(report,"Done\n");
            }
            finally
            {
                progress=saved;
                basePage=BasePage.None;
                dockActive=savedDock;
                dockSource=savedSource;
                builtAt=-10;
                Time.captureFramerate=oldRate;
                Destroy(frame);
                filmingGarden=false;
            }
        }
    }
}
#endif
