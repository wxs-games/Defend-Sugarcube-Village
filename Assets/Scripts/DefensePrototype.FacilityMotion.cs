using UnityEngine;

namespace Douyin.Prototype
{
    public sealed partial class DefensePrototype
    {
        // All attachment points are in the original 1152 x 380 sheet, with X relative to each sprite.
        private void DrawServiceMotion(Rect building, int sprite, float time)
        {
            Rect source = sprite == 0 ? new Rect(0, 48, 408, 323) :
                sprite == 1 ? new Rect(410, 0, 315, 380) : new Rect(729, 61, 423, 310);
            Matrix4x4 previous = GUI.matrix;
            Vector3 scale = new Vector3(building.width / source.width, building.height / source.height, 1);
            GUI.matrix = previous * Matrix4x4.Translate(building.position) * Matrix4x4.Scale(scale)
                * Matrix4x4.Translate(new Vector3(0, -source.y, 0));
            if (sprite == 0) DrawFreightCrane(dockActive ? Mathf.Min(11.999f, FreightTime()*12f/TruckClearAt) : time);
            else
            {
                FacilitySlice(new Rect(0, source.y, source.width, source.height), source);
                if (sprite == 1) DrawTowerSweep(time);
                else DrawServiceArm(time);
            }
            GUI.matrix = previous;
        }

        private void FacilitySlice(Rect area, Rect pixels)
        {
            GUI.DrawTextureWithTexCoords(area, serviceArt, new Rect(pixels.x / 1152,
                1 - pixels.yMax / 380, pixels.width / 1152, pixels.height / 380));
        }

        private Texture2D administrationHall;

        private void DrawFreightCrane(float time)
        {
            // Leave the old cable and suspended container out of the stationary silhouette.
            Rect left = new Rect(0, 48, 297, 323);
            Rect boom = new Rect(297, 48, 111, 62);
            Rect deck = new Rect(297, 240, 111, 131);
            FacilitySlice(left, left);
            FacilitySlice(boom, boom);
            FacilitySlice(deck, deck);
            if (!administrationHall) administrationHall = Resources.Load<Texture2D>("Outpost/Administration");
            if (administrationHall) GUI.DrawTexture(new Rect(0, 168, 178, 187), administrationHall);

            float cycle = Mathf.Repeat(time, 12);
            bool unloading = cycle < 6;
            float t = cycle % 6;
            float travel = MotionStep(t, 1.85f, 3.65f);
            float position = unloading ? travel : 1 - travel;
            float x = Mathf.Lerp(209, 347, position);
            float landing = Mathf.Lerp(216, 252, position);
            float lift = MotionStep(t, .9f, 1.8f) - MotionStep(t, 3.7f, 4.7f);
            float bottom = Mathf.Lerp(landing, 196 - 28 * position, lift);
            float slack = 1 - MotionStep(t, 0, .72f) + MotionStep(t, 4.93f, 5.8f);
            float grab = bottom - 43 - slack * Mathf.Lerp(10, 42, position);
            float rail = 136 - (x - 209) * .293f;
            float pin = Mathf.Max(rail + 2, grab - 10);
            Fill(new Rect(x - 14, rail - 9, 28, 12), Ink);
            Fill(new Rect(x - 10, rail - 7, 20, 7), Amber);
            for (int side = -1; side <= 1; side += 2)
            {
                MapLine(new Vector2(x + side * 7, rail), new Vector2(x, pin), 3, Ink);
                MapLine(new Vector2(x, pin), new Vector2(x + side * 32, grab), 4, Ink);
            }
            FacilitySlice(new Rect(x - 41, bottom - 44, 82, 46), new Rect(298, 192, 82, 46));
            Fill(new Rect(x - 37, grab - 4, 74, 8), Ink);
            Fill(new Rect(x - 34, grab - 3, 68, 5), Amber);
            Fill(new Rect(x - 5, pin - 4, 10, 8), slack < .01f ? Mint : Amber);
        }

        private static void DrawTowerSweep(float time)
        {
            Vector2 origin = new Vector2(174, 290);
            float phase = Mathf.Repeat(time / 3.6f, 1);
            for (int i = 12; i >= 0; i--)
            {
                float angle = (phase - i * .017f) * Mathf.PI * 2;
                Vector2 end = origin + new Vector2(74 * Mathf.Cos(angle), 18 * Mathf.Sin(angle));
                MapLine(origin, end, i == 0 ? 5 : 7, new Color(.55f, 1, 1, i == 0 ? 1 : .29f - i * .022f));
                if (i == 0)
                {
                    for (int band = 0; band < 6; band++)
                    {
                        Vector2 offset = Vector2.up * (band * 9 + 5);
                        MapLine(origin - offset, end - offset, 10, new Color(.05f, 1, .89f, .22f - band * .03f));
                    }
                    MapLine(end, end - Vector2.up * 55, 3, new Color(.3f, 1, 1, .73f));
                    MapLine(origin - Vector2.up * 55, end - Vector2.up * 55, 2, Mint);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float angle = .65f + i * 2.1f;
                float age = Mathf.Repeat(phase - angle / (2 * Mathf.PI), 1);
                if (age > .24f) continue;
                Vector2 hit = origin + new Vector2(47 * Mathf.Cos(angle), 13 * Mathf.Sin(angle));
                float radius = 6 + age * 48;
                Color glow = new Color(1, .86f, .24f, 1 - age * 4);
                Fill(new Rect(hit.x - 5, hit.y - 5, 10, 10), glow);
                MapLine(hit - Vector2.right * radius, hit + Vector2.right * radius, 3, glow);
                MapLine(hit - Vector2.up * radius, hit + Vector2.up * radius, 3, glow);
            }
        }

        private void DrawArmLink(Vector2 start, Vector2 end)
        {
            MapLine(start, end, 20, Ink);
            MapLine(start, end, 14, new Color(.81f, .39f, .045f));
            MapLine(start - Vector2.up * 3, end - Vector2.up * 3, 6, Amber);
            Vector2 ram = Vector2.Lerp(start, end, .55f);
            MapLine(ram, end, 6, Steel);
            DrawPivot(start, 26);
        }

        private void DrawPivot(Vector2 point, float size)
        {
            Rect joint = new Rect(point.x - size / 2, point.y - size / 2, size, size);
            FacilitySlice(joint, new Rect(1079, 202, 21, 21));
        }

        private Texture2D serviceHull, serviceTurret;
        // Cosmetic loaned equipment only. Never assign this to the player loadout.
        private int serviceGuest;
        private bool wasOnBaseMap, serviceVisitStarted;
        private float serviceVisitTime;
        private string ServiceGuestName =>  ControlWeaponName(ServiceDisplay);

        private void DrawServiceCrawler(float turn)
        {


            // The previous vehicle was painted into the garage. Restore the recessed
            // back wall only inside the bay, leaving the lift and its striped lip intact.
            Color steel = new Color(.16f,.16f,.21f);
            Fill(new Rect(135,177,180,75),new Color(.104f,.098f,.136f));
            for (int i=0;i<5;i++)
            {
                float x=137+i*35;
                Fill(new Rect(x,179,33,70),steel);
                Fill(new Rect(x,180,2,65),new Color(.23f,.22f,.26f));
            }
            Fill(new Rect(137,205,175,5),Ink);
            Fill(new Rect(144,246,165,6),Ink);
            DrawGroundShadow(new Rect(148,235,152,22));

            if (ServiceDisplay == MortarWeapon && starFrames != null)
            {
                int aim = Mathf.RoundToInt(7 + 7*turn);
                GUI.DrawTexture(new Rect(224-94,250-247*.5875f,188,256*.5875f),starFrames[aim].texture);
                return;
            }
            if (ServiceDisplay == SniperWeapon && homeWeaponMotion?[SniperWeapon]?.Length > 0)
            {
                var poses = homeWeaponMotion[SniperWeapon];
                int poseIndex = (int)(Time.unscaledTime * 12f) % poses.Length;
                GUI.DrawTexture(new Rect(142, 109, 164, 164), poses[poseIndex]);
                float scanY = 156 + Mathf.PingPong((Time.unscaledTime - serviceVisitTime) * 46, 74);
                Fill(new Rect(171, scanY - 6, 106, 7), new Color(.55f, .32f, 1, .28f));
                Fill(new Rect(171, scanY, 106, 2), new Color(.74f, .63f, 1));
                return;
            }
            if (!serviceHull) serviceHull = Resources.Load<Texture2D>("DefenseArena/CrawlerPivot");
            if (!serviceTurret) serviceTurret = Resources.Load<Texture2D>("DefenseArena/CrawlerTop");
            if (!serviceHull || !serviceTurret) return;
            int frame = Mathf.RoundToInt(turn*19);
            // Seat the tracks on the lift even at the wider diagonal silhouette.
            const float scale=.72f;
            float y = 250 - (218 + 11*Mathf.Sin(turn*Mathf.PI))*scale;
            float x0 = 224 - 128*scale;
            GUI.DrawTextureWithTexCoords(new Rect(x0,y,256*scale,256*scale), serviceHull,
                new Rect((frame%8)/8f,(3-frame/8)/4f,1/8f,1/4f));
            // Park the barrel away from the arm while the table turns.
            int pose = Mathf.RoundToInt(2+5*turn);
            // Foreshorten the barrel above the socket to clear the lintel in the service pose.
            const float folded = 53;
            GUI.DrawTextureWithTexCoords(new Rect(x0+32*scale,y+folded*scale,192*scale,(80-folded)*scale), serviceTurret,
                new Rect(pose%5*192/1024f,1-(pose/5*148+80)/1024f,192/1024f,80/1024f));
            GUI.DrawTextureWithTexCoords(new Rect(x0+32*scale,y+80*scale,192*scale,68*scale), serviceTurret,
                new Rect(pose%5*192/1024f,1-(pose/5+1)*148/1024f,192/1024f,68/1024f));
        }

        private void DrawServiceArm(float time)
        {
            Color wall = new Color(.113f, .112f, .156f);
            Fill(new Rect(266, 155, 106, 36), wall);
            Fill(new Rect(288, 183, 84, 23), wall);
            Fill(new Rect(313, 200, 59, 48), wall);
            Fill(new Rect(321, 156, 6, 90), Ink);
            Fill(new Rect(364, 156, 5, 90), Ink);

            float cycle = Mathf.Repeat(time-serviceVisitTime, 8);
            float t = cycle % 4;
            bool roof = cycle < 4;
            float turn = MotionStep(t,3,3.96f);
            DrawServiceCrawler(roof ? turn : 1-turn);
            var job=Fleet[ServiceDisplay];
            if (job.readyAt>0)
            {
                float remaining=Mathf.Clamp01((job.readyAt-BaseNow)/(float)Mathf.Max(1,job.seconds));
                if (job.wear*remaining>20 && ServiceDisplay!=SniperWeapon)
                    DrawWearMarks(222,220,Mathf.CeilToInt(job.wear*remaining));
            }
            for(int slot=0;slot<BaySlots;slot++)
                Fill(new Rect(143+slot*19,151,14,5),slot<BusyCount()?Mint:Steel);
            float approach = MotionStep(t, .12f, .96f) - MotionStep(t, 2.15f, 2.93f);
            float seam = MotionStep(t, 1, 2.1f);
            Vector2 contact = roof ? new Vector2(245 + 24 * seam, 183 + 13 * seam) :
                new Vector2(274 - 23 * seam, 228 + 5 * seam);
            if (ServiceDisplay == MortarWeapon)
                contact = roof ? new Vector2(241+13*seam,177+20*seam) : new Vector2(272-20*seam,217+13*seam);
            else if (ServiceDisplay == SniperWeapon)
                contact = roof ? new Vector2(251+15*seam,183+10*seam) : new Vector2(250-13*seam,233);
            Vector2 tip = Vector2.Lerp(new Vector2(303, 166), contact, approach);
            Vector2 wrist = tip + Vector2.Lerp(new Vector2(17, -18),
                roof ? new Vector2(16, -21) : new Vector2(18, -24), approach);
            Vector2 pivot = new Vector2(344, 247);
            Vector2 axis = wrist - pivot;
            Vector2 normal = new Vector2(-axis.y, axis.x).normalized;
            float extension = Mathf.Sqrt(Mathf.Max(0, 65 * 65 - axis.sqrMagnitude * .25f));
            Vector2 elbow = (pivot + wrist) * .5f + normal * extension;
            DrawArmLink(pivot, elbow);
            DrawArmLink(elbow, wrist);
            MapLine(wrist, tip, 13, Ink);
            MapLine(wrist, tip, 6, Steel);
            DrawPivot(wrist, 19);
            if (t < .96f || t > 2.15f) return;
            float flash = .66f + .32f * Mathf.Sin(time * 45);
            MapLine(tip - Vector2.right * 22, tip + Vector2.right * 22, 3, new Color(.4f, .91f, 1, flash));
            Fill(new Rect(tip.x - 10, tip.y - 10, 20, 20), new Color(.25f, .89f, 1, flash * .6f));
            Fill(new Rect(tip.x - 5, tip.y - 5, 10, 10), Color.white);
            for (int i = 0; i < 7; i++)
            {
                float age = Mathf.Repeat((t - .96f) * 4 + i * .27f, 1);
                Vector2 delta = new Vector2(-42 + i * 9, -48 + i % 3 * 15);
                Vector2 spark = tip + delta * age + Vector2.up * (44 * age * age);
                MapLine(spark, spark + delta * .15f, 3, new Color(1, .74f, .16f, 1 - age));
            }
        }
    }
}
