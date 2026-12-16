using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const string TaskX = "Garden.TaskX";
        private const string TaskY = "Garden.TaskY";
        private Rect liveCard, lastTaskBounds;
        private GUIStyle gardenClaimStyle;
        private Vector2 cardPress, cardOffset;
        private bool movingCard, cancelledPress;
        private float cardPressTime;
        private int cardControl;
        private static readonly string[] ObjectiveNames = {
            "守住第 1 关","建造工匠工坊","完成维修订单","米洛升至 2 级","领取委托奖励",
            "强化橡果投具","建造训练场","设施升至 2 级"
        };

        private void ResetTaskPosition()
        {
            PlayerPrefs.DeleteKey(TaskX);
            PlayerPrefs.DeleteKey(TaskY);
            PlayerPrefs.Save();
            liveCard = default;
        }

        private void HandleTaskGesture(float top,float bottom)
        {
            float w = 166, h = 112;
            Rect bounds = new Rect(7,top+5,540-w-14,bottom-top-h-10);
            if(bounds!=lastTaskBounds && cardControl==0)
            {
                liveCard=default;
                lastTaskBounds=bounds;
            }
            bool placing = liveCard.width==0;
            if (placing)
            {
                float initial = Mathf.InverseLerp(bounds.y,bounds.yMax,gardenTop+1220*gardenScale);
                liveCard = new Rect(bounds.x+bounds.width*PlayerPrefs.GetFloat(TaskX,0),
                    bounds.y+bounds.height*PlayerPrefs.GetFloat(TaskY,initial),w,h);
            }
            if (placing) SnapTaskToFreeSpace(top,bottom,bounds,w,h);
            Event e = Event.current;
            int id = GUIUtility.GetControlID(31479,FocusType.Passive);
            EventType kind=e.type;
            Vector2 pointer=e.mousePosition;
            if (!GUI.enabled || kind==EventType.Ignore || (cardControl!=0 && GUIUtility.hotControl!=cardControl))
            {
                if (cardControl!=0 && GUIUtility.hotControl==cardControl) GUIUtility.hotControl=0;
                if (movingCard) liveCard=default;
                movingCard=false;
                cardControl=0;
                return;
            }
            if (kind==EventType.MouseDown && e.button==0 && liveCard.Contains(pointer))
            {
                GUIUtility.hotControl=cardControl=id;
                cardPress=pointer;
                cardOffset=cardPress-liveCard.position;
                cardPressTime=Time.unscaledTime;
                cancelledPress=movingCard=false;
                e.Use();
                return;
            }
            if (cardControl==0) return;
            if (!cancelledPress && Time.unscaledTime-cardPressTime>=.4f) movingCard=true;
            if (kind!=EventType.MouseDrag && kind!=EventType.MouseUp) return;
            if (movingCard)
            {
                Vector2 p=pointer-cardOffset;
                liveCard.position=new Vector2(Mathf.Clamp(p.x,bounds.x,bounds.xMax),Mathf.Clamp(p.y,bounds.y,bounds.yMax));
            }
            else if ((pointer-cardPress).sqrMagnitude>64) cancelledPress=true;
            if (kind==EventType.MouseUp)
            {
                GUIUtility.hotControl=cardControl=0;
                if (movingCard)
                {
                    SnapTaskToFreeSpace(top,bottom,bounds,w,h);
                    PlayerPrefs.SetFloat(TaskX,(liveCard.x-bounds.x)/bounds.width);
                    PlayerPrefs.SetFloat(TaskY,(liveCard.y-bounds.y)/bounds.height);
                    PlayerPrefs.Save();
                }
                else if (!cancelledPress && liveCard.Contains(pointer)) ActivateLiveTask();
                movingCard=false;
            }
            e.Use();
        }

        private void SnapTaskToFreeSpace(float top,float bottom,Rect bounds,float w,float h)
        {
            // Leave every plot's action strip and reward bubble reachable.
            Rect[] targets = {
                GardenRect(300,235,258,352),GardenRect(689,282,174,274),
                GardenRect(50,558,292,324),GardenRect(505,550,362,344),
                GardenRect(60,880,263,278),GardenRect(610,955,204,139),
                GardenRect(500,1150,348,262),GardenRect(590,1425,207,158),
                GardenRect(407,948,102,163)
            };
            Vector2 nearest = Vector2.zero;
            float distance=float.MaxValue;
            for(float y=bounds.y;y<=bounds.yMax;y+=4)
            for(float x=bounds.x;x<=bounds.xMax;x+=4)
            {
                Rect slot=new Rect(x,y,w,h);
                float d=(slot.position-liveCard.position).sqrMagnitude;
                if (d>=distance) continue;
                bool free=true;
                foreach (Rect target in targets) if (slot.Overlaps(target)) { free=false; break; }
                if (!free) continue;
                nearest=slot.position;
                distance=d;
            }
            if(distance<float.MaxValue) liveCard.position=nearest;
        }

        private void ActivateLiveTask()
        {
            if(GetBaseSite(BaseSite.Command).level==0) { OpenTaskSite(BaseSite.Command); returningToTaskGuide=false; return; }
            if(CurrentBaseTask() is BaseAchievement task)
            {
                if(BaseAchievementReady(task.Id)) ClaimBaseAchievement(task);
                else FollowBaseTask(task.Id);
            }
            else if (DailyTaskReady) ClaimDailyTask();
            else if(progress.baseOperations.dailyTaskClaimDay!=SupplyDay) OpenTaskOperations(DailyTaskJob);
            else basePage=BasePage.Tasks;
            returningToTaskGuide=false;
        }

        private void DrawLiveTask()
        {
            if (Event.current.type!=EventType.Repaint) return;
            var current=CurrentBaseTask();
            bool done=!current.HasValue && progress.baseOperations.dailyTaskClaimDay==SupplyDay;
            bool ready=current.HasValue ? BaseAchievementReady(current.Value.Id) : DailyTaskReady;
            string title=done ? "今日已完成" : BaseJobs[DailyTaskJob].Name;
            if(current.HasValue)
                for(int i=0;i<BaseTasks.Length;i++)
                    if(BaseTasks[i].Id==current.Value.Id) title=ObjectiveNames[i];
            if(GetBaseSite(BaseSite.Command).level==0) { title="建造指挥中心"; ready=done=false; }
            title=RoomCopy(title);
            var r=liveCard;
            if(gardenClaimStyle==null) gardenClaimStyle=new GUIStyle(primaryButtonStyle){fontSize=18};
            GardenFrame(r,17);
            for(int i=0;i<3;i++) GardenBox(new Rect(r.center.x-10+i*8,r.y+8,4,4),Honey,2);
            GUI.Label(new Rect(r.x,r.y+12,r.width,26),movingCard ? "移动中" : "当前任务",homeWeaponStatusStyle);
            Fill(new Rect(r.x+16,r.y+39,r.width-32,1),new Color32(70,159,130,255));
            GUI.Label(new Rect(r.x+2,r.y+40,r.width-4,36),title,homeWeaponStatusStyle);
            var action=new Rect(r.x+24,r.y+76,r.width-48,26);
            GardenBox(action,ready ? Honey : new Color32(1,53,49,255),13);
            GUI.Label(action,done ? "列表" : ready ? "领取" : "0 / 1",ready ? gardenClaimStyle : homeWeaponStatusStyle);
        }
    }
}


