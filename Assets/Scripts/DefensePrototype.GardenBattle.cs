using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        static readonly int[] BuildAfter = { 0, 1, 4, 2, 5, 3, 7 };
        // Display names never replace the saved BaseSite ids or the model names.
        const string ScoutName="米洛", SmithName="杜克", KeeperName="榛婆婆", TrainerName="皮普";
        readonly struct Villager
        {
            public readonly string Name, Title, Role, ShortTrait, Trait, Card, Button;
            public Villager(string name,string title,string role,string shortTrait,string trait)
            {
                Name=name; Title=title; Role=role; ShortTrait=shortTrait; Trait=trait;
                Card=title+" · "+name;
                Button=name+"·"+shortTrait;
            }
        }
        static readonly Villager ScoutCard=new Villager(ScoutName,"橡果游侠","巡卫","投掷","投掷橡果");
        static Villager Resident(BaseSite site) => site switch
        {
            BaseSite.Command => KeeperCard,
            BaseSite.Salvage => SmithCard,
            BaseSite.Training => TrainerCard,
            BaseSite.Storage => PorterCard,
            BaseSite.Lookout => LookoutCard,
            BaseSite.Crops => GardenerCard,
            BaseSite.Post => MailCard,
            _ => throw new System.ArgumentOutOfRangeException(nameof(site))
        };
        static readonly Villager KeeperCard=new Villager(KeeperName,"老领航员","管事","鼓舞","全队伤害 +8%");
        static readonly Villager SmithCard=new Villager(SmithName,"火花铁匠","铁匠","强攻","伤害 +15%");
        static readonly Villager TrainerCard=new Villager(TrainerName,"瓶盖拳手","训练员","击退","击退近敌");
        static readonly Villager PorterCard=new Villager("布朗","方糖管家","搬运工","加固","防线上限 +15");
        static readonly Villager LookoutCard=new Villager("菲恩","叶哨斥候","瞭望员","标记","对首领和巨型虫伤害 +30%");
        static readonly Villager GardenerCard=new Villager("莉芙","晨露花匠","园艺师","修补","藤蔓命中修补 3 点防线");
        static readonly Villager MailCard=new Villager("奇奇","风脚邮差","邮差","加速","攻速 +12%");
        static readonly BaseSite[] JoinOrder = { BaseSite.Salvage, BaseSite.Storage, BaseSite.Crops, BaseSite.Training, BaseSite.Lookout, BaseSite.Post, BaseSite.Command };
        int deployedResidents;
        bool GardenField => AutoGarden;
        int CompanionSlots => stageIndex == 0 ? 0 : progress.clearedStages >= 14 ? 4 : progress.clearedStages >= 9 ? 3 : progress.clearedStages >= 4 ? 2 : 1;
        static int ResidentBit(BaseSite site) => 1 << (int)site;
        bool Joined(BaseSite site) => progress.baseOperations?.sites != null && GetBaseSite(site).level > 0 && (site != BaseSite.Command || progress.clearedStages >= 7);
        bool Deployed(BaseSite site) => (deployedResidents & ResidentBit(site)) != 0;

        int SelectedResidents()
        {
            int mask = 0, slots = CompanionSlots;
            for (int pass = 0; pass < 2 && slots > 0; pass++)
                foreach (var site in JoinOrder)
                {
                    int bit = ResidentBit(site);
                    if (!Joined(site) || ((progress.companionMask & bit) != 0) != (pass == 0)) continue;
                    mask |= bit;
                    if (--slots == 0) break;
                }
            return mask;
        }

        BaseSite? swapResident;
        void ChooseResident(BaseSite site)
        {
            if (!Joined(site) || CompanionSlots == 0) return;
            int mask = SelectedResidents();
            if ((mask & ResidentBit(site)) != 0)
            {
                swapResident = swapResident == site ? null : site;
                return;
            }
            if (swapResident.HasValue && (mask & ResidentBit(swapResident.Value)) != 0)
                mask &= ~ResidentBit(swapResident.Value);
            else foreach (var other in JoinOrder)
                if ((mask & ResidentBit(other)) != 0)
                {
                    mask &= ~ResidentBit(other);
                    break;
                }
            swapResident=null;
            progress.companionMask = mask | ResidentBit(site);
            SaveProgress();
        }

        void OpenFirstWorkshop()
        {
            if (stageIndex!=0 || state!=RunState.Won || progress.clearedStages<1) return;
            ReturnToBase();
            stageIndex = 1;
            EnterGardenSite(BaseSite.Salvage);
        }

        void DeployResidents()
        {
            deployedResidents = AutoGarden ? SelectedResidents() : 0;
            ResetWatch();
            PrepareCrew();
        }

        void AdvanceResidents(float delta)
        {
            if(AutoGarden) TickCrew(delta);
        }

        void DrawPatrolRoster()
        {
            int selected = SelectedResidents();
            int count = 1;
            foreach (var site in JoinOrder) if ((selected & ResidentBit(site)) != 0) count++;
            // The in-app menu can overlap both the party and stage picker.
            float right=Mathf.Clamp(menuLeft-12,287,518);
            GardenFrame(new Rect(22,70,right-22,58),21);
            GUI.Label(new Rect(41,74,right-144,48),"村庄守卫队",roomTitle);
            GUI.Label(new Rect(right-101,74,91,48),$"{count} / {CompanionSlots+1}",roomLight);
            RoomPanel(new Rect(22,137,496,170));
            void Nameplate(float x,Villager person)
            {
                GUI.Label(new Rect(x-43,249,86,25),person.Name,roomCenter);
                GUI.Label(new Rect(x-43,273,86,21),person.Title,rosterTitle);
            }
            if (Event.current.type == EventType.Repaint)
            {
                int index=0;
                float spacing=Mathf.Min(136,444f/count);
                float Centre(int i)=>270+(i-(count-1)*.5f)*spacing;
                DrawWatch(7,Centre(0),245,103,false);
                Nameplate(Centre(0),ScoutCard);
                foreach(var site in JoinOrder)
                {
                    if((selected & ResidentBit(site))==0) continue;
                    float x=Centre(++index);
                    DrawWatch((int)site,x,245,site==BaseSite.Salvage?108:102,false);
                    Nameplate(x,Resident(site));
                }
            }
            GardenFrame(new Rect(22,316,496,132),18);
            if(CompanionSlots==0)
            {
                GUI.Label(new Rect(32,332,476,42),"第一关 · "+ScoutName+"初次值岗",roomLight);
                GUI.Label(new Rect(32,380,476,39),"守住小径，回村建工坊请"+SmithName+"帮忙",roomLight);
                return;
            }
            for(int i=0;i<JoinOrder.Length;i++)
            {
                var site=JoinOrder[i];
                bool active=(selected & ResidentBit(site))!=0;
                var person=Resident(site);
                int gate=site==BaseSite.Command ? 7 : BuildAfter[(int)site];
                string label=Joined(site) ? person.Name+"·"+CrewShort[(int)site] : progress.clearedStages<gate ?
                    $"过第{gate}关开放" : RoomNames[(int)site]+"待建";
                if(active && swapResident==site) label="换下"+person.Name;
                RoomButton(new Rect(31+i%4*120,326+i/4*57,116,51),label,active?Mint:Amber,()=>ChooseResident(site),Joined(site));
            }
            GUI.Label(new Rect(389,385,120,45),CompanionSlots==1 && selected==0?"等待伙伴":"点击换人",roomLight);
        }

        readonly Sprite[] gardenPaths=new Sprite[RegionNames.Length];
        Sprite pathGround, pathWall;
        Sprite GardenPlate(int chapter)
        {
            if(gardenPaths[chapter]) return gardenPaths[chapter];
            string key=chapter==0 ? "GardenPath" : "GardenPath"+(chapter+1);
            var tex=Resources.Load<Texture2D>("MiniGarden/"+key);
            if(!tex && chapter>0) return GardenPlate(0);
            if(chapter==0) pathTexture=tex;
            var plate=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            plate.name=key;
            return gardenPaths[chapter]=plate;
        }
        Texture2D pathTexture;
        Material originalGround, originalRail, gardenMaterial;
        Sprite originalWall;
        bool pathShown;

        void SetGardenField()
        {
            if(heavyTravelArt) heavyTravelArt.forceRenderingOff=AutoGarden;
            if(muzzleView) muzzleView.forceRenderingOff=AutoGarden;
            weaponSelection.forceRenderingOff=AutoGarden;
            if (GardenField) pathGround=GardenPlate(stageIndex/ChapterSize);
            if (pathShown==GardenField) return;
            pathShown=GardenField;
            if(!pathWall)
            {
                originalGround=battlefieldArt.sharedMaterial;
                originalRail=blastWallFace.sharedMaterial;
                originalWall=blastWallFace.sprite;
                var rail=Resources.Load<Texture2D>("MiniGarden/GardenRail");
                PrepareGardenStrides();
                Sprite Tile(Texture2D tex,Rect rect,float pixels)=>Sprite.Create(tex,rect,Vector2.one*.5f,pixels,0,SpriteMeshType.FullRect);
                pathWall=Tile(rail,new Rect(0,0,rail.width,rail.height),rail.width/originalWall.bounds.size.x);
            }
            battlefieldArt.sharedMaterial=pathShown ? gardenMaterial : originalGround;
            blastWallFace.sharedMaterial=pathShown ? gardenMaterial : originalRail;
            blastWallFace.sprite=pathShown ? pathWall : originalWall;
            if(gatePanels!=null) foreach(var panel in gatePanels) if(panel && panel!=blastWallFace) panel.forceRenderingOff=pathShown;
            if(wallBreachView) wallBreachView.forceRenderingOff=pathShown;
        }

        void DrawFieldParty(float bottom)
        {
            if(Event.current.type!=EventType.Repaint || !AutoGarden) return;
            if(finaleLeader!=null) DrawFinale();
            DrawThrowPose();
            DrawGardenMagic();
            if(deployedResidents==0) return;

            int slot=0;
            foreach(var site in JoinOrder)
            {
                if(!Deployed(site)) continue;
                float x=SlotPixel(slot);
                DrawWatch((int)site,x,bottom-6,GardenDepth?101:84,true);
                slot++;
            }
            slot=0;
            foreach(var site in JoinOrder)
            {
                if(!Deployed(site)) continue;
                float x=SlotPixel(slot);
                DrawCrewEffects(site,x,bottom-6);
                slot++;
            }
        }
    }
}
