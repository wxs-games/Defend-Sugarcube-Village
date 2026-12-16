using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        static readonly string[] GearNames={"橡果投具","巡逻背包","瞭望镜"};
        string GearLabel(int i) => AutoGarden ? GearNames[i] : ControlWeaponName(i);

        void DrawVillageBench(float safeTop,float footer)
        {
            PrepareRooms();
            bool repairs=basePage==BasePage.Repairs;
            bool roster=!repairs && !choosingCharacterGrowth;
            if(Event.current.type==EventType.Repaint)
            {
                for(int y=0;y<LayoutHeight;y+=296)
                    GUI.DrawTextureWithTexCoords(new Rect(0,y,540,296),roomsB,new Rect(.504f,.006f,.49f,.487f));
                GardenBox(new Rect(16,roster?455:235,508,footer-(roster?470:250)),new Color32(255,237,195,245),20);
                if(!roster) DrawRoomScene(BaseSite.Salvage,safeTop,Occupied(BaseSite.Salvage)>0);
            }
            if(repairs)
            {
                RoomPanel(new Rect(20,233,500,footer-242));
                DrawServicePage(SupplyDay);
                RoomButton(new Rect(32,footer,476,76),returningToTaskGuide?"返回任务指引":"返回村庄",Mint,LeaveBasePage,sound:UiSound.Back);
                return;
            }
            if(roster)
            {
                DrawPatrolRoster();
                int mask=SelectedResidents();
                for(int i=0;i<JoinOrder.Length;i++)
                {
                    var site=JoinOrder[i];
                    var person=Resident(site);
                    float y=466+i*64;
                    RoomPanel(new Rect(29,y,482,61));
                    RoomLabel(new Rect(44,y+8,100,42),person.Name,labelStyle);
                    string note=Joined(site)?person.Trait:RoomNames[(int)site]+" · "+person.Title;
                    RoomLabel(new Rect(144,y+8,262,42),note,captionStyle);
                    RoomLabel(new Rect(413,y+8,79,42),!Joined(site)?"未加入":(mask&ResidentBit(site))!=0?"上阵":"候补",statusStyle);
                }
                RoomButton(new Rect(32,924,232,62),ScoutName+"培养",Mint,()=>OpenCharacterGrowth(0,false));
                RoomButton(new Rect(276,924,232,62),"装备改造",Amber,()=>OpenCharacterGrowth(0,true));
                RoomButton(new Rect(32,footer,476,76),"返回村庄",Mint,()=>{showLoadout=false;swapResident=null;},sound:UiSound.Back);
                return;
            }

            GardenFrame(new Rect(22,286,496,73),18);
            GUI.Label(new Rect(45,296,265,52),ScoutCard.Card,roomTitle);
            GUI.Label(new Rect(362,296,125,52),$"Lv.{CharacterRank(0)+1}",roomLight);
            for(int i=0;i<2;i++)
            {
                RoomIcon(new Rect(68+i*230,377,42,42),i);
                RoomLabel(new Rect(121+i*230,377,153,42),i==0?$"方糖 {progress.salvage}":$"绿叶 {progress.training}",labelStyle);
            }
            RoomButton(new Rect(32,434,232,61),"角色培养",showingEquipment?Steel:Mint,()=>OpenCharacterGrowth(0,false));
            RoomButton(new Rect(276,434,232,61),"装备改造",showingEquipment?Mint:Steel,()=>OpenCharacterGrowth(0,true));
            RoomPanel(new Rect(30,516,480,421));
            if(showingEquipment)
            {
                int rank=EquipmentRank(0),mode=EquipmentMode(0);
                RoomLabel(new Rect(58,545,414,50),$"橡果投具   +{rank} / {MaxEquipmentRank}",labelStyle);
                for(int j=0;j<2;j++)
                {
                    int choice=j;
                    string name=j==0?"硬壳橡果":"轻巧投袋";
                    RoomButton(new Rect(51+j*222,617,214,66),name+(rank>0 && j==mode?" · 已装配":""),
                        selectedEquipmentMode==j?Mint:Steel,()=>selectedEquipmentMode=choice);
                }
                int next=Mathf.Min(rank+1,MaxEquipmentRank);
                RoomLabel(new Rect(59,705,417,44),(rank==MaxEquipmentRank?"满级效果":"强化后")+
                    (selectedEquipmentMode==0?$"   伤害 +{next*6}%":$"   投掷间隔 -{next*5}%"),labelStyle);
                RoomButton(new Rect(54,778,432,61),rank==MaxEquipmentRank?"已满级":$"强化 · {EquipmentCost(rank)} 方糖",Mint,
                    ()=>ImproveEquipment(0,selectedEquipmentMode),rank<MaxEquipmentRank && progress.salvage>=EquipmentCost(rank));
                RoomButton(new Rect(54,850,432,57),"免费切换",Amber,()=>EquipMode(0,selectedEquipmentMode),rank>0 && mode!=selectedEquipmentMode);
            }
            else
            {
                int rank=CharacterRank(0);
                RoomLabel(new Rect(56,541,421,45),$"橡果投掷   ·   伤害 +{rank*200f/23:0.#}%",labelStyle);
                RoomMeter(new Rect(57,604,421,17),rank/(float)MaxCharacterRank);
                RoomLabel(new Rect(56,648,421,42),rank>=MaxCharacterRank?"已满级":$"升级需要 {WorkshopCost(rank)} 方糖和 {LeafCost(rank)} 绿叶",captionStyle);
                RoomButton(new Rect(55,708,430,65),"升级",Mint,()=>UpgradeCharacter(0),!confirmingGrowthReset && CanUpgradeCharacter(0));
                RoomButton(new Rect(55,791,430,61),confirmingGrowthReset?"确认重置":"免费重置",Amber,()=>{
                    if(confirmingGrowthReset)ResetCharacter(0);else confirmingGrowthReset=true;
                },rank>0);
                if(confirmingGrowthReset)RoomLabel(new Rect(55,862,430,45),"将退回培养投入的方糖和绿叶",captionStyle);
            }
            RoomButton(new Rect(32,footer,476,76),returningToTaskGuide?"返回任务指引":showLoadout?"返回守卫队":"返回村庄",Mint,CloseCharacterGrowth,sound:UiSound.Back);
        }
    }
}
