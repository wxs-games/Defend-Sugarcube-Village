using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private string ServiceSummary() =>
            $"耐久   赤隼 {100-Fleet[0].wear}　坠星 {100-Fleet[1].wear}　夜哨 {100-Fleet[2].wear}";

        private void DrawServiceMarker()
        {
            int id=ServiceDisplay;
            if (Fleet[id].readyAt>0)
            {
                Fill(new Rect(64,755,75,26),Ink);
                GUI.Label(new Rect(64,755,75,26),ClockLabel(Fleet[id].readyAt-BaseNow),homeWeaponStatusStyle);
            }
            else if (Fleet[0].wear>50 || Fleet[1].wear>50 || Fleet[2].wear>50)
            {
                MapLine(new Vector2(153,697),new Vector2(162,706),19,Ink);
                MapLine(new Vector2(154,698),new Vector2(161,705),16,Amber);
                Fill(new Rect(156,695,3,8),Ink);
                Fill(new Rect(156,705,3,3),Ink);
            }
        }

        private void DrawServicePage(string day)
        {
            long now=BaseNow;
            int active=ServiceDisplay;
            bool busy=Fleet[active].readyAt>0;
            string title=busy ? $"{GearLabel(active)}保养中  {ClockLabel(Fleet[active].readyAt-now)}  ·  备用装备可出战"
                              : $"工坊值班 · {SmithName}　保养期间仍可出发";
            GardenFrame(new Rect(51,242,438,39),15);
            GUI.Label(new Rect(51,242,438,39),Time.unscaledTime<noticeUntil ? serviceNotice : title,roomLight);
            RoomButton(new Rect(32,284,232,48),"装备保养",serviceTab!=1?Mint:Steel,()=>{serviceTab=0;confirmRush=-1;});
            RoomButton(new Rect(273,284,235,48),$"设施订单  {RepairsDone(day)}/3",serviceTab==1?Mint:Steel,()=>{serviceTab=1;confirmRush=-1;});
            if(serviceTab==1){DrawRepairOrders(day);return;}
            if(serviceTab==2 && Fleet[sortingTarget].readyAt>now){DrawServiceSort(now);return;}
            serviceTab=0;
            var data=progress.baseOperations;
            RoomLabel(new Rect(32,340,476,36),$"工坊保养 Lv.{BayLevel}  工位 {BusyCount()}/{BaySlots}  方糖 {progress.salvage}  蜜滴 {data.crystals}",captionStyle);
            for(int i=0;i<3;i++)
            {
                int id=i;
                var r=Fleet[id];
                int health=100-r.wear;
                bool servicing=r.readyAt>0;
                float y=384+112*i;
                RoomPanel(new Rect(32,y,476,104),listPanelSkin);
                if(!UnitOwned(id)){
                    DrawPart(id,new Rect(51,y+10,76,78));
                    RoomLabel(new Rect(138,y+28,340,48),GearLabel(id)+" · "+UnitLock(id)+" 后加入",captionStyle);
                    continue;
                }
                Color color=health>=80 ? Mint : health>=50 ? Amber : Coral;
                Fill(new Rect(40,y+18,4,65),servicing ? Vibe20.Cyan : color);
                if(Event.current.type==EventType.Repaint)
                {
                    RoomPanel(new Rect(49,y+10,80,81),PanelSkin.Disabled);
                    DrawPart(id,new Rect(51,y+10,76,78));
                    if(health<80 && !servicing) DrawWearMarks(83,y+67,r.wear);
                }
                string condition=servicing ? "备用装备出战" : r.tuned ? "已校准" :
                    health==0 ? "备用装备出战" : health<20 ? "严重受损" : health<50 ? "需要保养" : health<80 ? "轻度磨损" : "良好";
                RoomLabel(new Rect(138,y+6,203,34),$"{GearLabel(id)}   {health}%",labelStyle);
                DrawBar(new Rect(138,y+44,168,12),servicing ? 1f-(r.readyAt-now)/(float)Mathf.Max(1,r.seconds) : health*.01f,servicing ? Vibe20.Cyan : color);
                RoomLabel(new Rect(138,y+59,189,35),condition,captionStyle);
                string label=servicing ? ClockLabel(r.readyAt-now) : health==100 ? "无需保养" :
                    BusyCount()>=BaySlots ? "工位已满" : "保养 "+ClockLabel(ServiceSeconds(r.wear));
                RoomButton(new Rect(318,y+20,176,63),label,!servicing || focusedUnit==id ? Mint : Steel,()=>{
                    confirmRush=-1;
                    if(servicing) focusedUnit=id;
                    else BeginService(id);
                },servicing || (r.wear>0 && BusyCount()<BaySlots));
            }
            RoomLabel(new Rect(32,721,476,31),"离线保养 · 橡果投具保养后下次出战伤害 +3%",captionStyle);
            if (busy)
            {
                RoomButton(new Rect(32,763,228,60),"分拣减时  15秒",Mint,()=>{
                    sortingTarget=active;sorted=0;sortSeed=Random.Range(0,3);serviceTab=2;confirmRush=-1;
                });
                RoomButton(new Rect(269,763,239,60),"派遣邮局委托",Steel,()=>basePage=BasePage.Operations);
                RoomButton(new Rect(32,833,228,56),confirmRush==active?"确认花费 5 蜜滴":"5 蜜滴完成",Amber,()=>{
                    if(confirmRush!=active) confirmRush=active;
                    else FinishService(active,false);
                },data.crystals>=5);
                if (AdsAvailable) Offer(RewardAd.ServiceRush);
                if (AdsAvailable) RoomButton(new Rect(269,833,239,56),"看广告完成",Steel,()=>{
                    confirmRush=-1;adService=active;adServiceEnd=Fleet[active].readyAt;OpenAd(RewardAd.ServiceRush);
                });
            }
            else
            {
                RoomPanel(new Rect(32,763,476,120),listPanelSkin);
                RoomLabel(new Rect(46,774,448,42),"保养期间自动启用备用装备",labelStyle);
                RoomLabel(new Rect(46,822,448,42),"等级与装备保留，耐久耗尽也能继续出战。",captionStyle);
            }
            string upgrade=BayLevel>=5 ? "已满级" : $"升级  {BayCosts[BayLevel]} 方糖";
            RoomLabel(new Rect(32,901,255,62),BayLevel>=5 ? "3 工位 · 速度 +50%" :
                $"下级 {(BayLevel+2)/2} 工位 · +{BaySpeed[BayLevel]}%",captionStyle);
            RoomButton(new Rect(288,902,220,58),upgrade,Steel,UpgradeBay,BayLevel<5 && progress.salvage>=BayCosts[BayLevel]);
        }

        private static void DrawWearMarks(float x,float y,int wear)
        {
            for(int i=0;i<Mathf.Min(4,1+wear/25);i++)
            {
                Vector2 a=new Vector2(x-22+i*12,y-i%2*10);
                MapLine(a,a+new Vector2(7,-9),3,Ink);
                MapLine(a+Vector2.right,a+new Vector2(8,-9),1,Vibe20.Ivory);
            }
            if(wear<=80) return;
            for(int j=0;j<3;j++)
            {
                float f=Mathf.Repeat(Time.unscaledTime*1.4f+j/3f,1);
                float width=3+7*f;
                Fill(new Rect(x+21+5*Mathf.Sin(5*f),y-19-f*40,width,width),new Color(.28f,.28f,.34f,.9f*(1-f)));
            }
        }

        private Texture2D sortArt;

        private void DrawPart(int bin,Rect rect)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!sortArt) sortArt=Resources.Load<Texture2D>("Outpost/ServiceParts");
            if(sortArt) GUI.DrawTextureWithTexCoords(rect,sortArt,new Rect(bin/3f,0,1f/3,1));
        }

        private static readonly string[] SortNames={"齿轮","线圈","轴承"};
        private Texture2D sorterArt,sortTimer;
        private readonly Texture2D[] sortBins=new Texture2D[3];
        private float sortedAt=-10,missedAt=-10;

        private void DrawServiceSort(long now)
        {
            if(!sorterArt)
            {
                sorterArt=FieldArt("Sorter");
                sortTimer=FieldArt("Timer");
                for(int i=0;i<3;i++)sortBins[i]=FieldArt("Bin"+i);
            }
            float time=Time.unscaledTime;
            bool miss=time-missedAt<.65f;
            GUI.Label(new Rect(38,347,240,52),"零件分拣",homeStageTitleStyle);
            DrawPanelSkin(new Rect(357,347,147,50),PanelSkin.Disabled);
            GUI.DrawTexture(new Rect(369,354,31,32),sortTimer);
            GUI.Label(new Rect(403,347,88,46),ClockLabel(Fleet[sortingTarget].readyAt-now),buttonStyle);
            GUI.Label(new Rect(39,402,463,34),miss?"放错料箱，重新开始":"点选对应料箱，分对 5 件可减时 15 秒",captionStyle);
            GUI.DrawTexture(new Rect(32,446,476,218),sorterArt);
            int wanted=SortBin;
            float enter=Mathf.Clamp01((time-sortedAt)/.18f);
            float size=Mathf.Lerp(50,89,Mathf.SmoothStep(0,1,enter));
            DrawPart(wanted,new Rect(216-size/2,540-size/2,size,size));
            float scan=Mathf.Repeat(time*.67f,1);
            if(scan<.68f)
                Fill(new Rect(170,496+scan*128,92,2),new Color(.4f,.96f,1,.44f));
            GUI.Label(new Rect(273,485,115,62),SortNames[wanted],homeStageTitleStyle);
            GUI.Label(new Rect(276,548,112,36),$"已分 {sorted} / 5",captionStyle);
            for(int i=0;i<5;i++)
            {
                float x=135+i*56;
                Color light=miss?Coral:i<sorted?Mint:i==sorted?Amber:Steel;
                Fill(new Rect(x,627,50,14),light);
                Fill(new Rect(x,627,50,3),WithOpacity(Color.white,.24f));
            }
            for(int i=0;i<3;i++)
            {
                int bin=i;
                Rect area=new Rect(32+163*i,687,150,154);
                bool held=GUI.enabled && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
                if(held) area.y+=4;
                GUI.DrawTexture(area,sortBins[i]);
                DrawPart(i,new Rect(area.x+36,area.y+15,78,78));
                GUI.Label(new Rect(area.x,area.y+104,150,37),SortNames[i],buttonStyle);
                if(GUI.Button(new Rect(area.x,687,150,154),GUIContent.none,GUIStyle.none))
                {
                    if(bin==wanted){sortedAt=time;missedAt=-10;}
                    else missedAt=time;
                    PlayUiSound(bin==wanted?UiSound.Click:UiSound.Back);
                    SortPart(bin);
                }
            }
            DrawButton(new Rect(105,885,330,68),"返回保养",Steel,()=>serviceTab=0);
        }
    }
}
