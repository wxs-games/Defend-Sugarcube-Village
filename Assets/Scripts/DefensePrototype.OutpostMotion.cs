using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        private Texture2D truckFrames;
        private Texture2D dishFrames;

        private const float ForegroundRoadFraction = .085f;

        private static float RoadCentre(float y,float roadEnd)
        {
            // Same mirrored UV strip as the valley foreground. Continue its tangent under the HUD.
            if (y>810)
                y=810-(y-810)*810*ForegroundRoadFraction/(roadEnd-810);
            return 270 + 64*Mathf.SmoothStep(0,1,Mathf.InverseLerp(648,777,y))
                       + 4*Mathf.SmoothStep(0,1,Mathf.InverseLerp(764,810,y));
        }

        private Texture2D terraceArt;

        private void TerraceSlice(Rect target,float x,float y,float w,float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!terraceArt) terraceArt = Resources.Load<Texture2D>("Outpost/Terrace");
            if (terraceArt) GUI.DrawTextureWithTexCoords(target,terraceArt,
                new Rect(x/224,1-(y+h)/128,w/224,h/128));
        }

        private void DrawFloatingTower(Rect tower,float time)
        {
            float phase = time * 1.85f;
            float lift = 31 + 5*Mathf.Sin(phase);
            float x = tower.center.x;
            float floor = tower.yMax - 3;
            float radius = 76 - (lift-26)*.85f;
            DrawGroundShadow(new Rect(x-radius,floor-13,2*radius,27));
            TerraceSlice(new Rect(x-64,floor-14,128,28),0,64,128,28);
            tower.y -= lift;
            float keel = tower.yMax - 15;
            TerraceSlice(new Rect(x-48,keel+15,96,floor-keel-15),128,64,96,32);
            for (int i=0;i<5;i++)
            {
                float t = Mathf.Repeat(time*.68f+i*.4f+i*.07f,1);
                float y = Mathf.Lerp(floor,keel+15,t);
                Fill(new Rect(x+(i-2)*12-1,y,2,4),new Color(.56f,1,1,Mathf.Sin(t*Mathf.PI)));
            }
            DrawServiceMotion(tower,1,time);
            TerraceSlice(new Rect(x-64,keel,128,22),0,96,128,22);
        }

        private void DrawSupplyTruck(float time, float roadEnd)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!truckFrames) truckFrames = Resources.Load<Texture2D>("Outpost/Truck");
            // Centreline measured on the 540 x 810 valley plate. The truck passes
            // the pedestrian crossing during the worker's pause at the left end.
            // Keep the crossing at t=0 while the courier waits on the shoulder.
            // The extra foreground strip is in screen units, so convert its end back to map space.
            float speed = (roadEnd + 64 - 313) / 12f;
            float seconds = Mathf.Repeat(time + (746 - 313) / speed, 12f);
            float y = 313 + seconds * speed;
            float x = RoadCentre(y,roadEnd);
            // Use front and rear axle positions to steer smoothly across the join.
            float slope = (RoadCentre(y+14,roadEnd)-RoadCentre(y-14,roadEnd))/28;
            float yaw = Mathf.Atan(.68f * Mathf.Abs(slope));
            int frame = Mathf.Clamp(Mathf.RoundToInt(yaw * 31 / .46f), 0, 31);
            Rect uv = new Rect((frame%8 + (slope<0 ? 1 : 0))/8f, (3-frame/8)/4f,
                slope<0 ? -.125f : .125f, .25f);

            const float entrance = 351; // underside of the tunnel lintel
            GUI.BeginGroup(new Rect(0, entrance, 540, roadEnd - entrance));
            GUI.DrawTextureWithTexCoords(new Rect(x - 50, y - entrance - 61.25f, 100, 100), truckFrames, uv);
            GUI.EndGroup();
            Color light = seconds < 2.4f ? Mint : Amber;
            Fill(new Rect(230, 350, 6, 4), light);
            Fill(new Rect(304, 350, 6, 4), light);
        }

        private void DrawDish(Rect building, float time)
        {
            if (!dishFrames) dishFrames = Resources.Load<Texture2D>("Outpost/Dish");
            float sweep = .5f - .5f * Mathf.Cos(time * Mathf.PI / 3.6f);
            int index = Mathf.RoundToInt(sweep * 63);
            var area = new Rect(building.center.x - 132, building.y - 78, 210, 210);
            GUI.DrawTextureWithTexCoords(area, dishFrames,
                new Rect(index % 8 / 8f, (7 - index / 8) / 8f, .125f, .125f));
            float pulse = Mathf.Repeat(time, 1.8f);
            if (pulse < .18f || (pulse > .34f && pulse < .52f))
                Fill(new Rect(building.x + building.width * .64f, building.y + 5, 6, 7), Mint);
        }

        private static float MotionStep(float t, float start, float end)
        {
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));
        }

        private static void DrawHoist(Rect r, float time)
        {
            float t = Mathf.Repeat(time, 5);
            float reach = MotionStep(t, 1.1f, 2.5f) - MotionStep(t, 3.4f, 5);
            float lower = MotionStep(t, 0, .55f) - MotionStep(t, .7f, 1.2f)
                + MotionStep(t, 2.5f, 2.96f) - MotionStep(t, 3.1f, 3.55f);
            Vector2 baseJoint = new Vector2(r.x + 103, r.y + 28);
            Vector2 pulley = new Vector2(r.x + 25 + 60 * reach, r.y - 12);
            Vector2 midpoint = (baseJoint + pulley) / 2;
            Vector2 arm = pulley - baseJoint;
            Vector2 elbow = midpoint + new Vector2(-arm.y, arm.x).normalized *
                Mathf.Sqrt(48 * 48 - arm.sqrMagnitude * .25f);
            Vector2 hook = pulley + new Vector2(2 * Mathf.Sin(t * 5) * (1-lower), 23 + 37 * lower);
            MapLine(baseJoint, elbow, 13, Ink);
            MapLine(elbow, pulley, 13, Ink);
            MapLine(baseJoint, elbow, 8, Amber);
            MapLine(elbow, pulley, 8, Amber);
            MapLine(pulley, hook, 2, Ink);
            Fill(new Rect(elbow.x-5, elbow.y-5, 10, 10), Ink);
            Fill(new Rect(elbow.x-3, elbow.y-3, 6, 6), Amber);
            Fill(new Rect(hook.x-10, hook.y, 20, 6), Ink);
            if (t >= .55f && t < 3.4f)
            {
                float drop = Mathf.Clamp01((t-3)/.4f);
                float y = hook.y + 6 + 27 * drop * drop;
                Fill(new Rect(hook.x-9, y, 18, 13), Ink);
                Fill(new Rect(hook.x-7, y+2, 14, 9), Steel);
                Fill(new Rect(hook.x-7, y+2, 14, 2), Mint);
            }
        }

        private Texture2D yardFrames, staffFrames;

        private enum StaffRole { Radio, Inspector, Marshal }

        private void DrawStaff(StaffRole role,float left,float ground,float size,int strides,float time,float walk,float stop)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!staffFrames) staffFrames = Resources.Load<Texture2D>("Outpost/Staff");
            if (!staffFrames) return;
            float leg = walk+stop;
            float elapsed = Mathf.Repeat(time,2*leg);
            bool back = elapsed >= leg;
            float local = back ? elapsed-leg : elapsed;
            float progress = Mathf.Clamp01(local/walk);
            // One gait cycle advances half a sprite width, matching YardFrames.Leg.
            float x = left + (back ? 1-progress : progress)*size*.5f*strides;
            int frame = local < walk ? Mathf.FloorToInt(progress*strides*24)%24 :
                24+Mathf.Min(15,Mathf.FloorToInt((local-walk)*16/stop));
            frame += (int)role*40;
            DrawGroundShadow(new Rect(x-size*.32f,ground-4,size*.64f,9));
            var uv = new Rect((frame%8+(back?1:0))/8f,(15-frame/8)/16f,back?-.125f:.125f,.0625f);
            GUI.DrawTextureWithTexCoords(new Rect(x-size/2,ground-size+2,size,size),staffFrames,uv);
        }


        private void DrawGroundShadow(Rect rect)
        {
            if (!yardFrames) yardFrames = Resources.Load<Texture2D>("Outpost/Yard");
            GUI.DrawTextureWithTexCoords(rect, yardFrames, new Rect(.125f, 0, .125f, .25f));
        }

        private void DrawCourier(float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = Mathf.Repeat(time, 12);
            bool returning = t >= 6;
            float phase = Mathf.Clamp01((t % 6 - .6f) / 4.8f);
            const float size = 48;
            // Leave the pickup lane clear of the parcel at x=372.
            const int strides = 5;
            const float distance = strides * size * .5f;
            float x = 213 + (returning ? 1 - phase : phase) * distance;
            DrawWalker(x, 746, returning, phase, strides);
        }

        private void DrawWalker(float x, float ground, bool returning, float phase, int strides = 7)
        {
            const float size = 48;
            DrawGroundShadow(new Rect(x - 15, ground - 4, 30, 9));
            int frame = phase <= 0 || phase >= 1 ? 24 : Mathf.FloorToInt(phase * strides * 24) % 24;
            float u = (frame % 8 + (returning ? 1 : 0)) / 8f;
            var uv = new Rect(u, (3 - frame / 8) * .25f, returning ? -.125f : .125f, .25f);
            GUI.DrawTextureWithTexCoords(new Rect(x - size / 2, ground - size + 2, size, size), yardFrames, uv);
        }
    }
}
