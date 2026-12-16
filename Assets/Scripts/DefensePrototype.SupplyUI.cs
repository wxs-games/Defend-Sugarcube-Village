using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private void EnterSupply(int tab)
        {
            if (state!=RunState.Ready) return;
            RefreshSupply(BaseNow);
            basePage = BasePage.Activity;
            supplyTab = tab;
            exchangeSelection = -1;
            receiptUntil = 0;
            returningToTaskGuide = false;
            guidedOperation = NoGuidedOperation;
        }

        // Keep the delivery craft in the empty strip of sky above the task tower.
        private void DrawCourier(float top,float time)
        {
            Rect touch = new Rect(419,top+5,109,94);
            if (GUI.Button(touch,GUIContent.none,GUIStyle.none))
            {
                PlayUiSound(UiSound.Click);
                EnterSupply(0);
            }
            if (Event.current.type!=EventType.Repaint) return;
            float y = top+37+3.3f*Mathf.Sin(time*2.7f);
            CourierArt(472,y,time,Depot.auroraOn);
            DrawPanelSkin(new Rect(430,top+66,86,30),hudPanelSkin);
            GUI.Label(new Rect(430,top+66,86,30),"补给站",homeWeaponStatusStyle);
            if (FreeSupplyReady)
            {
                MapLine(new Vector2(507,y-16),new Vector2(516,y-7),15,Ink);
                MapLine(new Vector2(508,y-15),new Vector2(515,y-8),11,Vibe20.Gold);
            }
        }

        private void CourierArt(float x,float y,float t,bool aurora)
        {
            if(Event.current.type != EventType.Repaint) return;
            Color enamel = aurora ? (Color)new Color32(121,97,213,255) : new Color32(222,110,35,255);
            Color light = aurora ? (Color)Vibe20.Mint : Vibe20.Yellow;
            for (int s=-1;s<=1;s+=2)
            {
                float mx=x+s*31;
                if (aurora)
                    for (int i=0;i<3;i++)
                    {
                        float z = Mathf.Repeat(t*1.4f+.33f*i,.99f);
                        Fill(new Rect(mx-2+4*Mathf.Sin(t*5+i),y+2+z*20,3,4), WithOpacity(light,1-z));
                    }
                MapLine(new Vector2(x,y+2),new Vector2(mx,y-5),11,Ink);
                MapLine(new Vector2(x,y),new Vector2(mx,y-7),5,Vibe20.Silver);
                Fill(new Rect(mx-8,y-12,16,15),Ink);
                Fill(new Rect(mx-6,y-10,12,9),enamel);
                Fill(new Rect(mx-4,y-1,8,3),light);
                float r = 10+5*Mathf.Sin(t*39+s);
                Fill(new Rect(mx-16,y-15,32,4),WithOpacity(Vibe20.Silver,.53f));
                Fill(new Rect(mx-r,y-15,2*r,2),Vibe20.Ivory);
                MapLine(new Vector2(x+s*12,y+5),new Vector2(x+s*10,y+17),3,Ink);
            }
            DrawPanelSkin(new Rect(x-21,y-11,42,23),listPanelSkin);
            Fill(new Rect(x-15,y-6,30,10),Ink);
            Fill(new Rect(x-10,y-4,20,4),light);
            Fill(new Rect(x-13,y+11,26,17),Ink);
            Fill(new Rect(x-11,y+13,22,13),enamel);
            Fill(new Rect(x-10,y+14,20,3),Vibe20.Sand);
            Fill(new Rect(x-3,y+13,6,13),Vibe20.Steel);
            Fill(new Rect(x-2,y+16,4,5),light);
        }

        private void DrawBaseActivity()
        {
            RefreshSupply(BaseNow);
            RoomButton(new Rect(32,373,154,53),"物资",supplyTab==0?Mint:Steel,()=>EnterSupply(0));
            RoomButton(new Rect(193,373,154,53),"执勤",supplyTab==1?Mint:Steel,()=>EnterSupply(1));
            RoomButton(new Rect(354,373,154,53),"兑换",supplyTab==2?Mint:Steel,()=>EnterSupply(2));
            if (supplyTab==0) DrawSupplies();
            else if (supplyTab==1) DrawDuty();
            else DrawExchange();
            if (Time.unscaledTime<receiptUntil)
            {
                RoomPanel(new Rect(48,232,444,49),hudPanelSkin);
                RoomLabel(new Rect(48,232,444,49),supplyReceipt,homeWeaponStatusStyle);
            }
        }

        private void SupplyRow(float y,int icon,string title,string subtitle,string label,System.Action click,bool active,RewardAd ad=RewardAd.None)
        {
            RoomPanel(new Rect(32,y,476,97),listPanelSkin);
            if (icon<3) RoomIcon(new Rect(46,y+24,46,46),icon);
            else RoomIcon(new Rect(53,y+21,65,53),3);
            float x=icon<3?103:144;
            RoomLabel(new Rect(x,y+10,330-x,40),title,labelStyle);
            RoomLabel(new Rect(x,y+50,333-x,32),subtitle,captionStyle);
            if (ad==RewardAd.Drone || ad==RewardAd.Offline)
                active &= Time.unscaledTime >= allowExtraAt;
            if (active && ad!=RewardAd.None) Offer(ad);
            RoomButton(new Rect(337,y+19,157,59),label,ad==RewardAd.None?Mint:Amber,click,active);
        }

        private void DrawSupplies()
        {
            var d=Depot;
            bool welcome = !progress.baseOperations.welcomeBoostClaimed;
            int current = Mathf.Max(0,d.stamps-(d.checkedIn?1:0))%7;
            RoomPanel(new Rect(32,436,476,184),listPanelSkin);
            RoomLabel(new Rect(47,443,250,39),welcome?"开工赠礼":"七日签到",labelStyle);
            RoomLabel(new Rect(247,444,250,38),"累计签到 · 漏签不重置",homeWeaponStatusStyle);
            for(int i=0;i<7;i++)
            {
                bool first = i==0 && (welcome || d.welcomeToday);
                int icon=first?2:SignTypes[i];
                float x=46+64*i;
                bool done=i<current || i==current && d.checkedIn;
                RoomPanel(new Rect(x,484,59,67),done?PanelSkin.Disabled:i==current?PanelSkin.Action:PanelSkin.Hud);
                RoomIcon(new Rect(x+13,487,33,33),icon);
                RoomLabel(new Rect(x,520,59,26),done?"已领":(first?WelcomeCrystalReward:SignValues[i]).ToString(),homeWeaponStatusStyle);
            }
            RoomButton(new Rect(46,557,448,50),d.checkedIn?"今日已签到":welcome?"免费领 20 辉晶":$"签到领 {SignValues[current]} {CurrencyNames[SignTypes[current]]}",Mint,SignIn,!d.checkedIn);
            bool droneAd = AdsAvailable && DroneBonusReady;
            SupplyRow(631,0,"无人机空投",d.droneOpened?"已领 4 烬钢":$"免费领取 {PatrolSteel} 烬钢",
                !d.droneOpened?"免费领取":droneAd?"广告加领 4":"已领取",
                ()=>{if(!d.droneOpened) OpenPatrolCargo();else OpenAd(RewardAd.Drone);},
                !d.droneOpened||droneAd,droneAd?RewardAd.Drone:RewardAd.None);
            bool bonus = AdsAvailable && OfflineBonusReady && Cargo==0;
            int n=bonus?d.bonusCargo:Cargo;
            SupplyRow(738,1,"离线巡逻",n>0?BaseRewardText(n,n/4):"每半小时 1 烬钢",
                Cargo>0?"免费领取":bonus?"广告加领":d.bonusUsed?"已加领":"巡逻中",
                ()=>{if(Cargo>0) CollectIdle();else OpenAd(RewardAd.Offline);},
                Cargo>0||bonus,bonus?RewardAd.Offline:RewardAd.None);
            if (AdsAvailable)
                SupplyRow(845,2,"辉晶补给",welcome?"先领取开工赠礼":"每日一次 · 10 辉晶",
                    welcome?"待开启":CanWatchBaseCrystalAd?"看广告领":"已领取",
                    ()=>OpenAd(RewardAd.BaseCrystals),CanWatchBaseCrystalAd,RewardAd.BaseCrystals);
            else
                SupplyRow(845,2,"执勤奖励","完成两项事务可领辉晶","查看执勤",()=>EnterSupply(1),true);
            RoomLabel(new Rect(32,946,476,36),bonus?"每日可额外领取一份巡逻物资":"累计上限 6 小时 · 每满 2 小时另得 1 战术芯片",homeWeaponStatusStyle);
        }

        private void DrawDuty()
        {
            var d = Depot;
            RoomPanel(new Rect(32,437,476,102),listPanelSkin);
            RoomLabel(new Rect(48,446,275,36),$"今日执勤  {Mathf.Min(2,DutyScore)} / 2",labelStyle);
            RoomLabel(new Rect(48,487,272,32),"任选两项 · 3 烬钢、2 辉晶",captionStyle);
            RoomButton(new Rect(343,457,148,60),d.shiftClaimed?"已领取":"领取",Amber,()=>ClaimShift(false),!d.shiftClaimed&&DutyScore>=2);
            for(int i=0;i<DutyNames.Length;i++)
            {
                int index=i;
                bool done=(d.duties & (1<<i))!=0;
                float y=548+62*i;
                RoomPanel(new Rect(32,y,476,58),hudPanelSkin);
                Fill(new Rect(42,y+14,4,30),done?Mint:Vibe20.Slate);
                RoomLabel(new Rect(59,y+3,270,51),DutyNames[i],labelStyle);
                RoomButton(new Rect(348,y+5,145,48),done?"已完成":"查看",Steel,()=>VisitDuty((Duty)index),!done);
            }
            RoomPanel(new Rect(32,865,476,102),listPanelSkin);
            RoomLabel(new Rect(48,872,283,40),$"本周执勤  {Mathf.Min(4,d.dutyDays)} / 4 天",labelStyle);
            RoomLabel(new Rect(48,916,285,35),"10 辉晶、3 战术芯片",captionStyle);
            RoomButton(new Rect(343,885,148,60),d.weekClaimed?"已领取":"领取",Amber,()=>ClaimShift(true),!d.weekClaimed&&d.dutyDays>=4);
        }

        private void VisitDuty(Duty duty)
        {
            LeaveBasePage();
            switch(duty)
            {
                case Duty.Order: OpenService(); serviceTab=1; break;
                case Duty.Job: basePage=BasePage.Operations; break;
                case Duty.Service: OpenService(); serviceTab=0; break;
                case Duty.Growth: OpenCharacterGrowth(PrecisionCannon,true); break;
                case Duty.Defence: chapterIndex=stageIndex/ChapterSize; choosingStage=true; break;
            }
        }

        private void DrawExchange()
        {
            RoomLabel(new Rect(39,434,468,45),"物资每日各一次 · 涂装永久保留",captionStyle);
            for(int i=0;i<3;i++)
            {
                int k=i;
                int cost=ExchangeCosts[i];
                bool owned=i==2 && Depot.auroraOwned;
                bool used=i<2 && (Depot.dailyGoods&(1<<i))!=0;
                bool enough=progress.baseOperations.crystals>=cost;
                string label=owned?(Depot.auroraOn?"换回原色":"使用涂装"):used?"今日已兑":!enough?"辉晶不足":exchangeSelection==i?"确认兑换":$"{cost} 辉晶";
                SupplyRow(485+i*112,i==2?3:i,i==2?"极光涂装":i==0?"烬钢补给":"战术芯片",
                    i==2?"补给无人机专用":i==0?"8 烬钢":"2 战术芯片",label,()=>Exchange(k),owned||(!used&&enough));
            }
            RoomPanel(new Rect(32,830,476,118),hudPanelSkin);
            RoomLabel(new Rect(52,845,440,40),"基地加速",labelStyle);
            RoomLabel(new Rect(52,891,440,35),"委托或保养 5 辉晶 · 建造 10 辉晶",captionStyle);
        }
    }
}
