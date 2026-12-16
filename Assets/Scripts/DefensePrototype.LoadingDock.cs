using System;
using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private const float WalkIn = 2.6f;
        private const float PickAndTurn = 76f / 24f;
        private const float WalkOut = 4.5f;
        private const float HandoffDuration = WalkIn + PickAndTurn + WalkOut;
        private Texture2D carryFrames;
        private Texture2D parcelArt;
        private BaseSite dockSource;
        private bool dockActive;
        private float pickupStarted = -100;
        private const float UnloadedAt = 5.8f;
        private const float TruckClearAt = 7.6f;

#if UNITY_EDITOR
        // Only the isolated recorder advances a delivery by frame. Live saves always use UTC.
        private float freightPreviewSeconds = -1;
#endif

        // The dock presents a site's existing stock. Nothing is debited until collection.
        private void StartDockBatch(long now, long milliseconds)
        {
            if (dockActive || GetBaseSite(BaseSite.Storage).level <= 0) return;
            int parts = SiteStock(BaseSite.Salvage, now);
            int manuals = SiteStock(BaseSite.Training, now);
            if (parts == 0 && manuals == 0) return;
            dockSource = manuals > 0 && (parts == 0 || GetBaseSite(BaseSite.Training).dockStartedMs > 0)
                ? BaseSite.Training : BaseSite.Salvage;
            dockActive = true;
            BaseSiteProgress source = GetBaseSite(dockSource);
            int available = dockSource == BaseSite.Training ? manuals : parts;
            if (source.shipment <= 0 || source.shipment > available ||
                source.dockStartedMs <= 0 || source.dockStartedMs > milliseconds)
            {
                source.shipment = available;
                if (source.dockStartedMs <= 0 || source.dockStartedMs > milliseconds)
                    source.dockStartedMs = milliseconds;
                SaveProgress();
            }
        }

        private float FreightTime()
        {
            if (!dockActive) return 0;
#if UNITY_EDITOR
            if (manualOutpostPreview && freightPreviewSeconds >= 0) return freightPreviewSeconds;
#endif
            long elapsed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - GetBaseSite(dockSource).dockStartedMs;
            return Mathf.Max(0, elapsed * .001f);
        }

        private int DockSecondsLeft() => Mathf.Max(0, Mathf.CeilToInt(TruckClearAt - FreightTime()));

        private void DrawStockAction(BaseSite site, Rect area, int stock)
        {
            bool inbound = dockActive && dockSource == site;
            int left = inbound ? DockSecondsLeft() : 0;
            var source = GetBaseSite(site);
            long dispatch = source.dockStartedMs;
            int count = inbound ? source.shipment : stock;
            bool signed = WarehouseReceiptVisible && receiptSource == site && !inbound;
            string label = source.level == 0 ? "未建造" : signed && stock == 0 ? "已签收" :
                count <= 0 ? "暂无产出" : left > 0 ? $"送达还需 {left}秒" :
                inbound ? $"签收 +{count}" : $"自取 +{count}";
            // Capture the shipment shown by this button. An old callback must
            // never collect the next batch or reclassify it as a direct pickup.
            bool used = false;
            RoomButton(area, label, Mint, () =>
            {
                if (used || inbound != (dockActive && dockSource == site) ||
                    source != GetBaseSite(site) || source.dockStartedMs != dispatch) return;
                used = ClaimSiteStock(site, BaseNow) > 0;
            }, stock > 0 && count > 0 && left == 0 && !(signed && GardenClock - receiptStarted < 1));
        }

        private void DrawLoadingDock(float time)
        {
            if (GetBaseSite(BaseSite.Storage).level == 0 ||
                (builtSite == BaseSite.Storage && time - builtAt < .65f)) return;
            float pickup = time - pickupStarted;
            float t = FreightTime();
            if (Event.current.type == EventType.Repaint)
            {
                float engage = MotionStep(t, .35f, 1.5f);
                float travel = MotionStep(t, 2.6f, 4.8f);
                float retreat = MotionStep(t, UnloadedAt + .2f, TruckClearAt);
                float shift = (28 * engage + 54 * travel) * (1 - retreat);
                float lift = 25 * (MotionStep(t, 1.6f, 2.5f) - MotionStep(t, 4.9f, UnloadedAt));
                Vector2 fork = new Vector2(454 - shift, 668 + shift * .42f);
                DrawEmptyLift(fork, lift);
                if (dockActive)
                {
                    Vector2 crate = new Vector2(426 - 54 * travel, 668 + (28 + 54 * travel) * .42f);
                    DrawParcel(crate, lift);
                }
                else if (pickup < HandoffDuration) DrawHandoff(pickup);
            }
        }

        private Texture2D pickupArt;
        private Texture2D currencyArt;
        private GUIStyle currencyName, currencyValue;

        private void DrawCurrencyIcon(Rect rect,int index)
        {
            if (!currencyArt) currencyArt=Resources.Load<Texture2D>("Outpost/Currencies");
            if (currencyArt) GUI.DrawTextureWithTexCoords(rect,currencyArt,new Rect(index*.25f,0,.25f,1));
        }

        private void DrawCurrency(int index,float start,float top,string title,int amount)
        {
            if (currencyName==null)
            {
                currencyName=new GUIStyle(captionStyle){fontSize=16,alignment=TextAnchor.MiddleLeft};
                currencyValue=new GUIStyle(labelStyle){alignment=TextAnchor.MiddleLeft};
            }
            float x=start+index*124;
            DrawCurrencyIcon(new Rect(x,top-47,38,38),index);
            GUI.Label(new Rect(x+43,top-51,80,21),title,currencyName);
            string value=amount.ToString();
            currencyValue.fontSize=Mathf.Min(22,128/value.Length);
            GUI.Label(new Rect(x+43,top-32,80,28),value,currencyValue);
        }

        private static Rect RoofBadge(Rect plot, BaseSite source, float roofX, float roofY)
        {
            // Pickup atlas pointer tips are at (24,52) and (71,52) in the 96x54 sprite.
            float tip = source == BaseSite.Salvage ? 24 : 71;
            return new Rect(plot.x + plot.width * roofX - tip - 1, plot.y + plot.height * roofY - 53, 98, 56);
        }

        private void DrawStockOverlays(Rect workshop, Rect academy, Rect depot, long now, float time, bool paint)
        {
            if (paint && Event.current.type != EventType.Repaint) return;
            SiteBadge(BaseSite.Salvage,workshop,.73f,.25f,now,paint);
            SiteBadge(BaseSite.Training,academy,.26f,.23f,now,paint);
            if (!dockActive || GetBaseSite(BaseSite.Storage).level == 0 ||
                (builtSite == BaseSite.Storage && time - builtAt < .65f)) return;
            BaseSite source = dockSource;
            Rect badge = RoofBadge(depot,source,.5f,.04f);
            float arrival = Mathf.Clamp01(FreightTime()/TruckClearAt);
            if (StockBadge(badge,source,GetBaseSite(source).shipment,arrival,paint))
                ReceiveParcel(source,badge.center);
            else if (!paint && arrival >= 1 && GUI.Button(new Rect(349,662,49,58),GUIContent.none,GUIStyle.none))
                ReceiveParcel(source,badge.center);
        }

        private void SiteBadge(BaseSite site,Rect plot,float x,float y,long now,bool paint)
        {
            if (dockActive && site == dockSource) return;
            int stock = SiteStock(site,now);
            if (stock <= 0) return;
            Rect badge = RoofBadge(plot,site,x,y);
            if (!StockBadge(badge,site,stock,1,paint)) return;
            int earned = ClaimSiteStock(site,now);
            if (earned > 0) ShowStockPayout(site, badge.center, earned);
        }

        private bool StockBadge(Rect area,BaseSite site,int count,float arrival,bool paint)
        {
            if (paint)
            {
                if (arrival>=1 && area.Contains(Event.current.mousePosition) && Input.GetMouseButton(0)) area.y+=2;
                DrawStockBadge(area,site,count,arrival,true);
                return false;
            }
            if (arrival<1 || !GUI.Button(area,GUIContent.none,GUIStyle.none)) return false;
            PlayUiSound(UiSound.Click);
            return true;
        }

        private void DrawStockBadge(Rect r,BaseSite site,int count,float arrival,bool pointer=false)
        {
            bool parts = site==BaseSite.Salvage;
            if (!pickupArt) pickupArt=Resources.Load<Texture2D>("Outpost/Pickup");
            float x=r.center.x-48;
            float y=r.center.y-27;
            int row=(parts ? 0 : 1)+(pointer ? 0 : 2);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,96,54),pickupArt,
                new Rect(0,(3-row)*.25f,1,.25f));
            DrawCurrencyIcon(new Rect(x+7,y+7,33,33),parts?0:1);
            GUI.Label(new Rect(x+43,y+9,45,31),arrival>=1?$"+{count}":count.ToString(),homeWeaponStatusStyle);
            if (arrival<1)
            {
                Fill(new Rect(x+49,y+35,32,3),Ink);
                Fill(new Rect(x+49,y+35,32*arrival,3),parts ? Vibe20.Gold : Vibe20.Cyan);
            }
        }

        private void ReceiveParcel(BaseSite source, Vector2 origin)
        {
            if (!dockActive || source != dockSource || state != RunState.Ready) return;
            int earned = ClaimSiteStock(source, BaseNow);
            if (earned > 0) ShowStockPayout(source, origin, earned);
        }

        private void ShowStockPayout(BaseSite site, Vector2 origin, int earned)
        {
            payoutOrigin = origin;
            payoutSite = site;
            payoutCount = earned;
            payoutAt = Time.unscaledTime;
        }

        private void LiftSlice(Rect pixels, Rect area)
        {
            GUI.DrawTextureWithTexCoords(area, outpostAtlas, new Rect(pixels.x / 1254,
                1 - pixels.yMax / 1254, pixels.width / 1254, pixels.height / 1254));
        }

        private void DrawEmptyLift(Vector2 fork, float lift)
        {
            float x = fork.x + 15;
            float y = fork.y - 61;
            DrawGroundShadow(new Rect(x - 9, fork.y - 14, 55, 19));
            // Cab and upper mast are two regions of the original transparent atlas.
            LiftSlice(new Rect(612, 866, 192, 312), new Rect(x, y, 38.4f, 62.4f));
            LiftSlice(new Rect(542, 866, 70, 131), new Rect(x - 14, y, 14, 26.2f));
            Fill(new Rect(x - 12, y + 23, 12, 31), Ink);
            Fill(new Rect(x - 10, y + 23, 3, 28), Steel);
            Fill(new Rect(x - 3, y + 23, 2, 28), Steel);
            for (int i = 0; i < 2; i++)
            {
                Vector2 root = new Vector2(x - 9 + i * 7, fork.y - lift - 11 + 3 * i);
                Vector2 end = root + new Vector2(-23, 9);
                MapLine(root, end, 4, Ink);
                MapLine(root, end, 2, Steel);
            }
        }

        private void DrawParcel(Vector2 ground, float lift)
        {
            DrawGroundShadow(new Rect(ground.x - 17, ground.y - 6, 34, 11));
            DrawBox(ground.x, ground.y - lift);
        }

        private void DrawBox(float x, float y)
        {
            if (!parcelArt) parcelArt = Resources.Load<Texture2D>("Outpost/Parcel");
            GUI.DrawTexture(new Rect(x - 14, y - 27, 28, 28), parcelArt);
        }

        private void DrawHandoff(float t)
        {
            const float pickupX = 395;
            const float floor = 703;
            if (t < WalkIn)
            {
                float approach = t / WalkIn;
                DrawWalker(pickupX + 168 * (1 - approach), floor, true, approach);
                DrawParcel(new Vector2(372, 702), 0);
                return;
            }

            // Keep both feet planted through the grip, then take nine 20-unit strides.
            float local = t - WalkIn;
            float distance = Mathf.Clamp01((local - PickAndTurn) / WalkOut) * 180;
            float x = pickupX + distance;
            int frame = local < PickAndTurn ? Mathf.Min(75, (int)(local * 24)) :
                76 + (int)(distance * 24 / 20) % 24;
            DrawGroundShadow(new Rect(x - 15, floor - 4, 30, 9));
            float turn = MotionStep(local, 2.04f, 3.16f);
            float raised = MotionStep(local, 1.03f, 1.86f);
            float offset = Mathf.Lerp(-23, -18 * Mathf.Cos(turn * Mathf.PI), raised);
            DrawGroundShadow(new Rect(x + offset - 17, floor - 7, 34, 11));
            if (!carryFrames) carryFrames = Resources.Load<Texture2D>("Outpost/Carry");
            const float pixelsPerUnit = 2.45f;
            Rect area = new Rect(x - 96 / pixelsPerUnit, floor - 142 / pixelsPerUnit,
                192 / pixelsPerUnit, 160 / pixelsPerUnit);
            Rect uv = new Rect(frame % 10 * .1f, (9 - frame / 10) * .1f, .1f, .1f);
            GUI.DrawTextureWithTexCoords(area, carryFrames, uv);
        }
    }
}
