#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        public IEnumerator CheckPortrait()
        {
            if(!manualOutpostPreview || filmingGarden || state!=RunState.Ready || !wasOnBaseMap) yield break;
            const string path="Library/PortraitCheck/";
            Directory.CreateDirectory(path);
            File.WriteAllText(path+"log.txt","Isolated portrait check\n");
            var saved=progress;
            var settings=(stageIndex,chapterIndex,selectedBaseSite,retryStageFromBase,Application.runInBackground,Time.captureFramerate);
            var end=new WaitForEndOfFrame();
            Texture2D frame=null;
            int left=0,low=0;
            string id="";
            void Shot(string page)
            {
                frame.ReadPixels(new Rect(left,low,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(path+id+"-"+page+".png",frame.EncodeToPNG());
            }
            void Check(bool ok,string label)
            {
                if(!ok)throw new System.Exception(id+" "+label);
            }
            filmingGarden=true;
            try
            {
                Application.runInBackground=true;
                Time.captureFramerate=30;
                progress=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(saved));
                progress.clearedStages=14;
                progress.heardGardenEcho=true;
                foreach(var site in JoinOrder) GetBaseSite(site).level=2;
                stageIndex=chapterIndex=0;
                foreach(var spec in new[]{("16",9f,16f),("18",9f,18f),("195",9f,19.5f),("20",9f,20f),("Xiaomi",400f,890f),("21",9f,21f),("Pad",3f,4f)})
                {
                    id=spec.Item1;
                    float k=Mathf.Min(Screen.width/spec.Item2,Screen.height/spec.Item3,720f/spec.Item2);
                    int w=2*Mathf.FloorToInt(spec.Item2*k/2),h=2*Mathf.FloorToInt(spec.Item3*k/2);
                    left=(Screen.width-w)/2;low=(Screen.height-h)/2;
                    frame=new Texture2D(w,h,TextureFormat.RGB24,false);
                    previewSurface=new Vector2(w,h);
                    previewInsets=new Vector4(h*.047f,h*.033f,0,0);
                    previewMenu=new Vector2(w*.78f,h*.119f);
                    FitCamera();
                    yield return end;
                    yield return end;
                    Shot("Home");
                    var v=PortraitViewport(Screen.width,Screen.height);
                    float scale=v.width/LayoutWidth;
                    GetPortraitSafeInsets(v,scale,out float t,out float b);
                    Check(Mathf.Abs(gardenScale-540f/910)<.001f,"aspect");
                    Check(v.y+t*scale>=low+previewMenu.y-1 && v.y+b*scale>=low+previewInsets.y-1,"safe bounds");
                    Check(liveCard.y>=t+64 && liveCard.yMax<=LayoutHeight-b-84,"task");
                    Check(modalTop>=t && modalTop+ContentHeight<=LayoutHeight-b+.01f,"dialog");
                    EnterGardenSite(BaseSite.Salvage);yield return end;Shot("Room");LeaveBasePage();
                    showLoadout=true;yield return end;Shot("Team");showLoadout=false;
                    OpenCharacterGrowth(0,false);yield return end;Shot("Growth");CloseCharacterGrowth();showLoadout=false;
                    GardenAdventure();yield return end;Shot("Stages");choosingStage=false;
                    stageIndex=0;
                    StartStory(VillageStory.Echo);yield return end;Shot("Story");CloseStory();
                    StartBattleFromBase();gardenDraftDelay=60;
                    for(int j=0;j<28;j++)yield return end;
                    Check(state==RunState.Fighting,"battle");
                    Shot("Field");
                    foreach(var p in new[]{new Vector2(-2,3),new Vector2(0,0),new Vector2(2,-2)})
                    {
                        var screen=arenaCamera.WorldToScreenPoint((Vector3)p+impactCameraOffset);
                        Check(v.Contains(new Vector2(screen.x,Screen.height-screen.y)) && (ScreenPointOnArena(screen)-p).magnitude<.005f,"world input");
                    }
                    OfferGardenDraft();yield return end;Shot("Draft");
                    state=RunState.Paused;yield return end;Shot("Pause");
                    state=RunState.Won;resultTitleAt=Time.unscaledTime-1;yield return end;Shot("Result");
                    state=RunState.Lost;yield return end;Shot("Loss");
                    state=RunState.Ready;
                    ResetRun();state=RunState.Ready;
                    File.AppendAllText(path+"log.txt",$"OK {id} {w}x{h} viewport {v} top {t:F1} bottom {b:F1}\n");
                    Destroy(frame);frame=null;
                }
                File.AppendAllText(path+"log.txt","Done\n");
            }
            finally
            {
                if(story!=VillageStory.None) CloseStory();
                if(frame) Destroy(frame);
                previewSurface=Vector2.zero;
                progress=saved;
                (stageIndex,chapterIndex,selectedBaseSite,retryStageFromBase,Application.runInBackground,Time.captureFramerate)=settings;
                basePage=BasePage.None;
                showLoadout=choosingCharacterGrowth=choosingStage=filmingGarden=false;
                FitCamera();ResetRun();state=RunState.Ready;
            }
        }
    }
}
#endif
