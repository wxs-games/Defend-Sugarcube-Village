#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        public IEnumerator CaptureBench()
        {
            if(!manualOutpostPreview || filmingGarden || !wasOnBaseMap || state!=RunState.Ready)yield break;
            const string path="Library/BenchPreview/";
            Directory.CreateDirectory(path);
            var saved=progress;
            int oldStage=stageIndex;
            var settings=(serviceTab,focusedUnit,confirmRush,serviceGuest,serviceVisitTime,serviceVisitStarted,Application.runInBackground);
            var end=new WaitForEndOfFrame();
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            string log=path+"checks.txt";
            File.WriteAllText(log,"Isolated bench test\n");
            void Check(bool ok,string label)
            {
                File.AppendAllText(log,(ok?"OK ":"FAIL ")+label+"\n");
                if(!ok)throw new System.Exception(label);
            }
            void Tap(int x,int y){probeClick=null;roomProbe=true;probePoint=new Vector2(x,y);}
            void Press(){roomProbe=false;Check(probeClick!=null,"button "+probePoint);probeClick();probeClick=null;}
            void Shot(string name)
            {
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(path+name+".jpg",frame.EncodeToJPG(95));
            }
            filmingGarden=true;
            try
            {
                Application.runInBackground=true;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.clearedStages=12;
                stageIndex=UnlockedStage;
                progress.salvage=100;progress.training=10;
                progress.characterRanks[0]=progress.equipmentRanks[0]=0;
                progress.equipmentModes[0]=0;
                showLoadout=true;
                Tap(136,952);yield return end;Shot("Team");Press();
                Tap(265,738);yield return end;Shot("Growth");Press();
                Check(CharacterRank(0)==1 && progress.salvage==92 && progress.training==9,"upgrade");
                Tap(373,467);yield return end;Press();
                Tap(394,648);yield return end;Press();
                Tap(270,807);yield return end;Shot("Gear");Press();
                Check(EquipmentMode(0)==1 && EquipmentRank(0)==1 && progress.salvage==82,"equip");
                Tap(127,647);yield return end;Press();
                Tap(270,882);yield return end;Press();
                Check(EquipmentMode(0)==0 && progress.salvage==82,"swap");
                CloseCharacterGrowth();showLoadout=false;
                FollowBaseTask(BaseMilestone.Repaired);
                Tap(122,308);yield return end;Shot("Orders");Press();
                Fleet[0].wear=25;Fleet[0].readyAt=0;
                Tap(408,435);yield return end;Shot("Service");Press();
                Check(Fleet[0].readyAt>BaseNow,"service");
                LeaveBasePage();Check(basePage==BasePage.Tasks,"return to tasks");
                File.AppendAllText(log,"Done\n");
            }
            finally
            {
                Destroy(frame);
                progress=saved;
                stageIndex=oldStage;
                roomProbe=showLoadout=choosingCharacterGrowth=returningToTaskGuide=filmingGarden=false;
                probeClick=null;basePage=BasePage.None;
                (serviceTab,focusedUnit,confirmRush,serviceGuest,serviceVisitTime,serviceVisitStarted,Application.runInBackground)=settings;
            }
        }
    }
}
#endif
